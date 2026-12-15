using System.Net;
using System.Text;
using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;
using CodeEditor_Api.Auth;
using CodeEditor_Api.DTOs;
using CodeEditor_Api.Models;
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
    public async Task<IActionResult> QueueRun([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "projects/{idProject}/files/{idFile}/run")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();

        if (string.IsNullOrWhiteSpace(idProject) || string.IsNullOrWhiteSpace(idFile))
        {
            return new BadRequestResult();
        }

        var userId = UserContext.GetUserId(req);

        Files? file;

        try
        {
            file = await _projectRepository.GetFileAsync(idProject, idFile, userId);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }

        if (file is null)
        {
            return new NotFoundResult();
        }

        if (file.Language is null || string.IsNullOrWhiteSpace(file.BlobName))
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
            ContainerGroupName = $"code-run-{runId}",
            ExpiresAt = now + Run.QueueLifetime
        };

        var created = await _runs.CreateAsync(run);

        try
        {
            await _executionQueue.EnqueueAsync(run, input.Content);
        }
        catch (ServiceBusException)
        {
            run.Status = RunStatus.Failed;
            run.Error = "The queue is temporarily unavailable.";
            await _runs.TryReplaceAsync(run, created.ETag);
            return new ObjectResult(run.Error)
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }

        return new AcceptedResult($"/api/runs/{runId}", new { runId });
    }

    [Function("GetRun")]
    public async Task<IActionResult> GetRun([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "runs/{runId}")] HttpRequest req)
    {
        var runId = req.RouteValues["runId"]?.ToString();

        if (string.IsNullOrWhiteSpace(runId))
        {
            return new BadRequestResult();
        }

        var response = await _runs.GetAsync(runId, UserContext.GetUserId(req));

        if (response is null)
        {
            return new NotFoundResult();
        }

        req.HttpContext.Response.Headers.CacheControl = "no-store";
        var run = response.Resource;
        if (run.ExpireIfDue(DateTimeOffset.UtcNow))
        {
            // A worker might have finished while we were reading the run.
            if (await _runs.TryReplaceAsync(run, response.ETag) is null)
            {
                var latest = await _runs.GetAsync(run.Id, run.UserId);
                if (latest is null) return new NotFoundResult();
                run = latest.Resource;
            }
        }

        var dto = new GetRunDto
        {
            RunId = run.Id,
            Status = run.Status,
            ExitCode = run.ExitCode,
            Output = run.Output,
            Error = run.Error
        };

        return new OkObjectResult(dto);
    }
}
