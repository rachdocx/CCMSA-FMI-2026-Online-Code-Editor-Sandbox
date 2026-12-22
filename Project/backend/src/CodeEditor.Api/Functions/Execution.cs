using System.Net;
using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;
using CodeEditor_Api.Auth;
using CodeEditor_Api.DTOs;
using CodeEditor_Api.Repositories;
using CodeEditor_Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;

namespace CodeEditor_Api.Functions;

public class Execution
{
    private readonly ProjectRepository _projectRepository;
    private readonly RunRepository _runs;
    private readonly ExecutionQueue _executionQueue;

    public Execution(ProjectRepository projectRepository, RunRepository runs, ExecutionQueue executionQueue)
    {
        _projectRepository = projectRepository;
        _runs = runs;
        _executionQueue = executionQueue;
    }

    [Function("ExecutionQueue")]
    public async Task<IActionResult> QueueRun([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "projects/{idProject}/files/{idFile}/run")] HttpRequest req, string idProject, string idFile)
    {
        var userId = UserContext.GetUserId(req);

        var file = await _projectRepository.GetFileAsync(idProject, idFile, userId);
        if (file is null) return new NotFoundResult();

        if (file.Language is null)
        {
            return new BadRequestObjectResult("This file cannot be run.");
        }

        var input = await req.ReadFromJsonAsync<UpdateFileContentDto>();
        if (input?.Content is null)
        {
            return new BadRequestObjectResult("Source code is required.");
        }

        var runId = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;

        var run = new Run
        {
            Id = runId,
            UserId = userId,
            ProjectId = idProject,
            FileId = idFile,
            Language = file.Language.Value.ToString(),
            ExpiresAt = now + Run.QueueLifetime
        };

        await _runs.CreateAsync(run);

        try
        {
            await _executionQueue.EnqueueAsync(run, input.Content);
        }
        catch (ServiceBusException)
        {
            run.Status = RunStatus.Failed;
            run.Error = "The queue is temporarily unavailable.";
            await _runs.SaveAsync(run);
            return new ObjectResult(run.Error)
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }

        return new AcceptedResult($"/api/runs/{runId}", new { runId });
    }

    [Function("GetRun")]
    public async Task<IActionResult> GetRun([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "runs/{runId:guid}")] HttpRequest req, string runId)
    {
        try
        {
            var run = await _runs.GetAsync(runId, UserContext.GetUserId(req));
            req.HttpContext.Response.Headers.CacheControl = "no-store";
            run.ExpireIfDue(DateTimeOffset.UtcNow);

            return new OkObjectResult(new GetRunDto
            {
                RunId = run.Id,
                Status = run.Status,
                ExitCode = run.ExitCode,
                Output = run.Output,
                Error = run.Error
            });
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }
    }
}
