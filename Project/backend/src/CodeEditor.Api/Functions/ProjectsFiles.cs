using CodeEditor_Api.DTOs;
using CodeEditor_Api.Models;
using CodeEditor_Api.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CodeEditor_Api.Functions;

public class ProjectsFiles
{
    private readonly ILogger<Files> _logger;
    private readonly ProjectRepository _projectRepository;

    public ProjectsFiles(ILogger<Files> logger, ProjectRepository projectRepository)
    {
        _logger = logger;
        _projectRepository = projectRepository;
    }

    [Function("CreateFile")]
    public async Task<IActionResult> CreateFile([HttpTrigger(AuthorizationLevel.Function, "post", Route ="projects/{id}/files")] HttpRequest req)
    {
        var now = DateTime.UtcNow;

        var input = await req.ReadFromJsonAsync<CreateFileDto>();

        var file = new Files
        {
            FileId = Guid.NewGuid().ToString(),
            Name = input.Name,
            Language = input.Language,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var id = req.RouteValues["id"]?.ToString();
        var userId = "local-test-user";

        var savedFiles = await _projectRepository.AddFilesAsync(id, userId, file);

        _logger.LogInformation("Created File {fileId}", file.FileId);

        return new OkObjectResult(savedFiles);
    }
}
