using CodeEditor_Api.DTOs;
using CodeEditor_Api.Models;
using CodeEditor_Api.Repositories;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Azure.Cosmos;
using CodeEditor_Api.Models.Enums;
using CodeEditor_Api.Auth;
using System.Net;

namespace CodeEditor_Api.Functions;

public class ProjectsFiles
{
    private readonly ILogger<Files> _logger;
    private readonly ProjectRepository _projectRepository;
    private readonly FileStorageRepository _fileStorageRepository;


    private static FileLanguage? GetLanguage(string name)
    {
        return Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".py" => FileLanguage.Python,
            ".c" => FileLanguage.C,
            ".cpp" => FileLanguage.Cpp,
            ".java" => FileLanguage.Java,
            ".js" => FileLanguage.JavaScript,
            _ => null
        };
    }

    public ProjectsFiles(ILogger<Files> logger, ProjectRepository projectRepository, FileStorageRepository fileStorageRepository)
    {
        _logger = logger;
        _projectRepository = projectRepository;
        _fileStorageRepository = fileStorageRepository;
    }

    [Function("CreateFile")]
    public async Task<IActionResult> CreateFile([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route ="projects/{idProject}/files")] HttpRequest req)
    {
        var now = DateTime.UtcNow;

        var input = await req.ReadFromJsonAsync<CreateFileDto>();

        if (string.IsNullOrWhiteSpace(input?.Name))
        {
            return new BadRequestResult();
        }

        var name = input.Name.Trim();
        var language = GetLanguage(name);
        if (language is null)
        {
            return new BadRequestObjectResult("Use a .py, .c, .cpp, .java or .js file.");
        }

        var file = new Files
        {
            FileId = Guid.NewGuid().ToString(),
            Name = name,
            Language = language,
            CreatedAt = now,
            UpdatedAt = now,
        };


        var idProject = req.RouteValues["idProject"]?.ToString();
        var userId = UserContext.GetUserId(req);

        if(idProject is null)
        {
            return new BadRequestResult();
        }
        try
        {
            var savedFiles = await _projectRepository.AddFilesAsync(idProject, userId, file);
            await _fileStorageRepository.UploadAsync(file, "");

            _logger.LogInformation("Created File {fileId}", file.FileId);

            return new OkObjectResult(GetProjectDto.FromModel(savedFiles));
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            return new ConflictObjectResult("The project changed. Refresh and try again.");
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }

    }

    [Function("GetFileContent")]
    public async Task<IActionResult> GetFileContent([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route ="projects/{idProject}/files/{idFile}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();
        var userId = UserContext.GetUserId(req);

        if (idProject is null || idFile is null)
        {
            return new BadRequestResult();
        }

        try{
            var file = await _projectRepository.GetFileAsync(idProject, idFile, userId);

            if(file is null)
            {
                return new NotFoundResult();
            }

            var content = await _fileStorageRepository.DownloadContentAsync(file);

            var dto = new GetFileContentDto
            {
                FileId = file.FileId,
                Name = file.Name,
                Language = file.Language,
                Content = content
            };

            return new OkObjectResult(dto);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }
    }

    [Function("UpdateFileContent")]
    public async Task<IActionResult> UpdateFileContent([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "projects/{idProject}/files/{idFile}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();
        var userId = UserContext.GetUserId(req);

        if (idProject is null || idFile is null)
        {
            return new BadRequestResult();
        }

        var content = await req.ReadFromJsonAsync<UpdateFileContentDto>();

        if (content?.Content is null)
        {
            return new BadRequestResult();
        }

        try
        {
            var file = await _projectRepository.GetFileAsync(idProject, idFile, userId);

            if (file is null)
            {
                return new NotFoundResult();
            }
            
            await _fileStorageRepository.UploadAsync(file, content.Content);

            return new OkObjectResult(

                new GetFileContentDto
                {
                    FileId = file.FileId,
                    Name = file.Name,
                    Language = file.Language,
                    Content = content.Content
                }
            );
        }catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }

    }

    [Function("DeleteFile")]
    public async Task<IActionResult> DeleteFile([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "projects/{idProject}/files/{idFile}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();
        var userId = UserContext.GetUserId(req);

        if (idProject is null || idFile is null)
        {
            return new BadRequestResult();
        }

        try
        {
            var file = await _projectRepository.DeleteFileAsync(idProject, idFile, userId);
            if (file is null) return new NotFoundResult();

            await _fileStorageRepository.DeleteAsync(file);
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
