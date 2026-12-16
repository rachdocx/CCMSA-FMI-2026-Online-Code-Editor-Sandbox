using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;
using CodeEditor.Worker.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker;

public class RunWorker(RunRepository runs, ContainerInstanceService runner, ILogger<RunWorker> logger)
{
    [Function("CleanupExpiredRuns")]
    public async Task CleanupExpiredRuns([TimerTrigger("0 */5 * * * *")] TimerInfo timer)
    {
        await Task.WhenAll(runs.ExpirePendingRunsAsync(), runner.DeleteExpiredGroupsAsync());
    }

    [Function("ProcessRun")]
    public async Task ProcessRun([ServiceBusTrigger(RunJob.QueueName, Connection = "ExecutionBus")] ServiceBusReceivedMessage message)
    {
        RunJob? job;
        
        try
        {
            job = message.Body.ToObjectFromJson<RunJob>(JsonSerializerOptions.Web);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid run job {MessageId}", message.MessageId);
            return;
        }

        if (job is null || string.IsNullOrWhiteSpace(job.RunId) || string.IsNullOrWhiteSpace(job.UserId))
        {
            logger.LogWarning("Run job {MessageId} has no run ID or owner", message.MessageId);
            return;
        }

        var stored = await runs.GetAsync(job.RunId, job.UserId);
        if (stored is null) return;

        var run = stored.Resource;
        
        if (run.IsTerminal)
        {
            await runner.DeleteGroupAsync(run.ContainerGroupName);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        if (run.ExpireIfDue(now))
        {
            if (await runs.TryReplaceAsync(run, stored.ETag) is not null && run.JobSequenceNumber.HasValue)
            {
                await runner.DeleteGroupAsync(run.ContainerGroupName);
            }
            return;
        }

        if (!run.TryStart(message.SequenceNumber, now)) return;

        var claim = await runs.TryReplaceAsync(run, stored.ETag);
        if (claim is null) return;

        await ExecuteAsync(run, job.Source);

        // Only the worker that saved the result should remove the container.
        if (await runs.TryReplaceAsync(run, claim.ETag) is not null)
        {
            await runner.DeleteGroupAsync(run.ContainerGroupName);
        }
    }

    private async Task ExecuteAsync(Run run, string source)
    {
        if (source is null)
        {
            run.Status = RunStatus.Failed;
            run.Error = "The job has no source code. Submit the file again.";
            return;
        }

        try
        {
            var result = await runner.RunCode(source, run.Language, run.ContainerGroupName, run.ExpiresAt);
            run.ExitCode = result.ExitCode;
            run.Output = result.Output;
            run.Status = RunStatus.Finished;
        }
        catch (TimeoutException)
        {
            run.Status = RunStatus.TimedOut;
            run.Error = "The container run timed out.";
        }
        catch (Exception ex) when (ex is RequestFailedException or AuthenticationFailedException
            or InvalidOperationException or JsonException)
        {
            logger.LogError(ex, "Could not execute run {RunId}", run.Id);
            run.Status = RunStatus.Failed;
            run.Error = "The worker could not execute the run.";
        }
    }
}
