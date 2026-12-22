using CodeEditor_Api.Models;
using Microsoft.Azure.Cosmos;

namespace CodeEditor_Api.Repositories;

public class ProjectRepository
{
    private readonly Container _container;

    public static string BlobNameBuilder(string userId, string projectId, string fileId)
    {
        return $"users/{userId}/projects/{projectId}/{fileId}";
    }
    public ProjectRepository(CosmosClient cosmosClient)
    {
        _container = cosmosClient.GetContainer("CodeEditor", "Projects");
    }
    
    // PROJECTS BUSINESS LOGIC: 
    // Creates a Project 
    public async Task<Project> CreateAsync(Project project)
    {
        var response = await _container.CreateItemAsync(project, new PartitionKey(project.UserId));

        return response.Resource;
    }

    // Returns a project by its id and if it's owned my a user
    public async Task<Project> GetByIdAsync(string id, string userId)
    {
        var response = await _container.ReadItemAsync<Project>(id, new PartitionKey(userId));

        return response.Resource;
    }

    // Returns all of the projects of a specific user
    public async Task<IReadOnlyList<Project>> GetProjectByUserAsync(string userId)
    {
        using var query = _container.GetItemQueryIterator<Project>(
            new QueryDefinition("SELECT * FROM c"),
            requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(userId) });

        var projects = new List<Project>();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync();
            projects.AddRange(page);
        }
        return projects;
    }

    public async Task<Project> DeleteById(string id, string userId)
    {
        var key = new PartitionKey(userId);
        var project = await _container.ReadItemAsync<Project>(id, key);
        await _container.DeleteItemAsync<Project>(id, key,
            new ItemRequestOptions { IfMatchEtag = project.ETag });
        return project.Resource;
    }

    // FILES BUSINESS LOGIC:

    public async Task<Project> AddFilesAsync(string id, string userId, Files file)
    {
        var response = await _container.ReadItemAsync<Project>(id, new PartitionKey(userId));

        var project = response.Resource;

        file.BlobName = BlobNameBuilder(userId, project.ProjectId, file.FileId);
        
        project.Files.Add(file);

        project.UpdatedAt = DateTime.UtcNow;

        var updated = await _container.ReplaceItemAsync(project, id, new PartitionKey(userId),
            new ItemRequestOptions { IfMatchEtag = response.ETag });

        return updated.Resource;
    }

    public async Task<Files?> GetFileAsync(string idProject, string idFile, string userId)
    {
        try
        {
            var project = await GetByIdAsync(idProject, userId);
            return project.Files.FirstOrDefault(file => file.FileId == idFile);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<Files?> DeleteFileAsync(string projectId, string fileId, string userId)
    {
        var key = new PartitionKey(userId);
        var response = await _container.ReadItemAsync<Project>(projectId, key);
        var project = response.Resource;
        var file = project.Files.FirstOrDefault(file => file.FileId == fileId);
        if (file is null) return null;

        project.Files.Remove(file);
        project.UpdatedAt = DateTime.UtcNow;
        await _container.ReplaceItemAsync(project, projectId, key,
            new ItemRequestOptions { IfMatchEtag = response.ETag });
        return file;
    }
}
