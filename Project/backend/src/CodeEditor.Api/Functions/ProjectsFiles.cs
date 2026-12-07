using CodeEditor_Api.DTOs;
using CodeEditor_Api.Models;
using CodeEditor_Api.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Azure.Cosmos;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CodeEditor_Api.Functions;

public class ProjectsFiles
{
    private readonly ILogger<Files> _logger;
    private readonly ProjectRepository _projectRepository;
    private readonly FileStorageRepository _fileStorageRepository;

    public ProjectsFiles(ILogger<Files> logger, ProjectRepository projectRepository, FileStorageRepository fileStorageRepository)
    {
        _logger = logger;
        _projectRepository = projectRepository;
        _fileStorageRepository = fileStorageRepository;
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
        await _fileStorageRepository.UploadAsync(file, "");

        _logger.LogInformation("Created File {fileId}", file.FileId);

        return new OkObjectResult(GetProjectDto.FromModel(savedFiles));
    }

    [Function("GetFileContent")]
    public async Task<IActionResult> GetFileContent([HttpTrigger(AuthorizationLevel.Function, "get", Route ="projects/{idProject}/files/{idFile}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();
        var userId = "local-test-user";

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
    public async Task<IActionResult> UpdateFileContent([HttpTrigger(AuthorizationLevel.Function, "put", Route = "projects/{idProject}/files/{idFile}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();
        var userId = "local-test-user";

        var content = await req.ReadFromJsonAsync<UpdateFileContentDto>();

        if(content is null)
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
    public async Task<IActionResult> DeleteFile([HttpTrigger(AuthorizationLevel.Function, "delete", Route = "projects/{idProject}/files/{idFile}")] HttpRequest req)
    {
        var idProject = req.RouteValues["idProject"]?.ToString();
        var idFile = req.RouteValues["idFile"]?.ToString();
        var userId = "local-test-user";

        if(idProject is null)
        {
            return new BadRequestResult();
        }

        if(idFile is null)
        {
            return new BadRequestResult();
        }

        try
        {
            var file = await _projectRepository.GetFileAsync(idProject, idFile, userId);

            if(file is null)
            {
                return new BadRequestResult();
            }

            await _fileStorageRepository.DeleteAsync(file);
            await _projectRepository.DeleteFilesAsync(idProject, file, userId);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new NotFoundResult();
        }

        return new NoContentResult();
    }
}
