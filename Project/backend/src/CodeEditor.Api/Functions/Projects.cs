using CodeEditor_Api.DTOs;
using CodeEditor_Api.Models;
using CodeEditor_Api.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using CodeEditor_Api.Auth;
using Microsoft.Azure.Cosmos;
using System.Net;
namespace CodeEditor.Api;
public class Projects
{
    private readonly ILogger<Projects> _logger;
    private readonly ProjectRepository _projectRepository;
    private readonly FileStorageRepository _fileStorageRepository;

    public Projects(ILogger<Projects> logger, ProjectRepository projectRepository, FileStorageRepository fileStorageRepository)
    {
        _logger = logger;
        _projectRepository = projectRepository;
        _fileStorageRepository = fileStorageRepository;
    }

    [Function("CreateProject")]
    public async Task<IActionResult> CreateProject([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route = "projects")] HttpRequest req)
    {
        var now = DateTime.UtcNow;

        var input = await req.ReadFromJsonAsync<CreateProjectDto>();
        
        if (string.IsNullOrWhiteSpace(input?.Name))
        {
            return new BadRequestResult();
        }

        var project = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            UserId = UserContext.GetUserId(req),
            Name = input.Name.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        var savedProject = await _projectRepository.CreateAsync(project);

        _logger.LogInformation("Created project {ProjectId}", savedProject.ProjectId);

        return new OkObjectResult(GetProjectDto.FromModel(project));
    }

    [Function("GetProjectById")]
    public async Task<IActionResult> GetProjectById([HttpTrigger(AuthorizationLevel.Anonymous,"get",Route = "projects/{idProject}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();

        if(idProject is null)
        {
            return new BadRequestResult();
        }

        var userId = UserContext.GetUserId(req);

        try
        {
            var project = await _projectRepository.GetByIdAsync(idProject, userId);
            return new OkObjectResult(GetProjectDto.FromModel(project));

        }catch(CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }
    }

    [Function("GetProjectByUser")]
    public async Task<IActionResult> GetProjectsByUser([HttpTrigger(AuthorizationLevel.Anonymous,"get",Route = "projects")] HttpRequest req)
    {
        var userId = UserContext.GetUserId(req);

        var projects = await _projectRepository.GetProjectByUserAsync(userId);

        var dtos = new List<GetProjectDto>();
        foreach (Project p in projects)
        {
            dtos.Add(GetProjectDto.FromModel(p));
        }
        return new OkObjectResult(dtos);

    }

    [Function("DeleteProjectById")]
    public async Task<IActionResult> DeleteProjectById([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "projects/{idProject}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();

        if(idProject is null)
        {
            return new BadRequestResult();
        }

        var userId = UserContext.GetUserId(req);

        try
        {        
            var project = await _projectRepository.DeleteById(idProject, userId);
            foreach (var file in project.Files)
            {
                if (file.BlobName is not null)
                {
                    await _fileStorageRepository.DeleteAsync(file);
                }
            }
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            return new ConflictObjectResult("The project changed. Refresh and try again.");
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }

        return new NoContentResult();
    }
}