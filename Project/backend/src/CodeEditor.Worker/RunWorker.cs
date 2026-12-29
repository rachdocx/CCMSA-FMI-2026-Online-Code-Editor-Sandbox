using System.Diagnostics;
using CodeEditor.Execution;
using CodeEditor.Worker.Services;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker;

public class RunWorker
{
    private readonly IRunStore _runs;
    private readonly IRunner _runner;
    private readonly ILogger<RunWorker> _logger;

    public RunWorker(IRunStore runs, IRunner runner, ILogger<RunWorker> logger)
    {
        _runs = runs;
        _runner = runner;
        _logger = logger;
    }

    public async Task ProcessRunAsync(RunJob job, CancellationToken token)
    {
        var run = await _runs.GetAsync(job.RunId, job.UserId);
        if (run.Status != RunStatus.Queued && run.Status != RunStatus.Running) return;

        run.ExpireIfDue(DateTimeOffset.UtcNow);
        if (run.Status == RunStatus.Expired)
        {
            await _runs.SaveAsync(run);
            _logger.LogWarning("Run {RunId} for {Language} expired before execution", run.Id, run.Language);
            return;
        }

        run.Status = RunStatus.Running;
        run.ExpiresAt = DateTimeOffset.UtcNow + Run.ExecutionLimit;
        await _runs.SaveAsync(run);

        var timer = Stopwatch.StartNew();
        var level = LogLevel.Information;
        string? errorType = null;
        try
        {
            var result = await _runner.ExecuteAsync(run.Language, job.Source, token);
            run.ExitCode = result.ExitCode;
            run.Output = result.Output;
            if (result.TimedOut)
            {
                level = LogLevel.Warning;
                run.Status = RunStatus.TimedOut;
                run.Error = "The container run timed out.";
            }
            else
            {
                run.Status = RunStatus.Finished;
                run.Error = null;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            run.Status = RunStatus.Queued;
            run.ExpiresAt = DateTimeOffset.UtcNow + Run.QueueLifetime;
            await _runs.SaveAsync(run);
            throw;
        }
        catch (Exception ex)
        {
            level = LogLevel.Error;
            errorType = ex.GetType().Name;
            run.Status = RunStatus.Failed;
            run.Error = "The worker could not execute the run.";
        }

        timer.Stop();
        await _runs.SaveAsync(run);
        _logger.Log(level,
            "Saved run {RunId} for {Language}. Status {RunStatus}, execution {ExecutionMs} ms, exit code {ExitCode}, error {ErrorType}",
            run.Id, run.Language, run.Status.ToString(), timer.ElapsedMilliseconds, run.ExitCode, errorType);
    }
}
