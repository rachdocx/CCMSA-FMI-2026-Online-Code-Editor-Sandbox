using CodeEditor_Api.DTOs;
using CodeEditor_Api.Models;
using CodeEditor_Api.Models.Enums;
using CodeEditor_Api.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Api;

public class Projects
{
    private readonly ILogger<Projects> _logger;
    private readonly ProjectRepository _projectRepository;

    public Projects(ILogger<Projects> logger, ProjectRepository projectRepository)
    {
        _logger = logger;
        _projectRepository = projectRepository;
    }

    [Function("CreateProject")]
    public async Task<IActionResult> CreateProject([HttpTrigger(AuthorizationLevel.Function,"post",Route = "projects")] HttpRequest req)
    {
        var now = DateTime.UtcNow;

        var input = await req.ReadFromJsonAsync<CreateProjectDto>();
        
        var project = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            UserId = "local-test-user",
            Name = input.Name,
            Language = input.Language,
            CreatedAt = now,
            UpdatedAt = now
        };

        var savedProject = await _projectRepository.CreateAsync(project);

        _logger.LogInformation("Created project {ProjectId}", savedProject.ProjectId);

        return new OkObjectResult(savedProject);
    }
}