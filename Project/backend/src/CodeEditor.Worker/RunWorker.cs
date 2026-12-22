using CodeEditor.Execution;
using CodeEditor.Worker.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker;

public class RunWorker
{
    private readonly RunRepository _runs;
    private readonly SessionService _sessions;
    private readonly ILogger<RunWorker> _logger;

    public RunWorker(RunRepository runs, SessionService sessions, ILogger<RunWorker> logger)
    {
        _runs = runs;
        _sessions = sessions;
        _logger = logger;
    }

    [Function("ProcessRun")]
    public async Task ProcessRun([ServiceBusTrigger(RunJob.QueueName, Connection = "ExecutionBus")] RunJob job)
    {
        // query the db for the metadata that was not sent via the service bus
        var run = await _runs.GetAsync(job.RunId, job.UserId);
        run.Status = RunStatus.Running;
        run.ExpiresAt = DateTimeOffset.UtcNow + Run.ExecutionLimit;
        // updates the db that the request started running
        await _runs.SaveAsync(run);

        try
        {
            // start the container
            var result = await _sessions.ExecuteAsync(run.Id, run.Language, job.Source);
            // update the metadata
            run.ExitCode = result.ExitCode;
            run.Output = result.Output;
            run.Status = result.TimedOut ? RunStatus.TimedOut : RunStatus.Finished;
            run.Error = result.TimedOut ? "The container run timed out." : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not execute run {RunId}", run.Id);
            run.Status = RunStatus.Failed;
            run.Error = "The worker could not execute the run.";
        }

        await _runs.SaveAsync(run);
    }
}
