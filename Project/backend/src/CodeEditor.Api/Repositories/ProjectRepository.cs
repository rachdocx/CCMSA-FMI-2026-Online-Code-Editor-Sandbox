using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;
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
        var query = _container.GetItemQueryIterator<Project>(
            new QueryDefinition("SELECT * FROM c WHERE c.UserId = @userId").WithParameter("@userId", userId), 
            requestOptions: new QueryRequestOptions
            {
                PartitionKey = new PartitionKey(userId)
            }
        );

        var page = await query.ReadNextAsync();
        return page.ToList();
    }

    // Deletes a project by id if it's owned by a specific user
    public async Task DeleteById(string id, string userId)
    {   
        await _container.DeleteItemAsync<Project>(id, new PartitionKey(userId));

        //TODO: implement recursive delte in the blob storage
    }

    // FILES BUSINESS LOGIC:

    public async Task<Project> AddFilesAsync(string id, string userId, Files file)
    {
        var response = await _container.ReadItemAsync<Project>(id, new PartitionKey(userId));

        var project = response.Resource;

        file.BlobName = BlobNameBuilder(userId, project.ProjectId, file.FileId);
        
        project.Files.Add(file);

        project.UpdatedAt = DateTime.UtcNow;

        var updated = await _container.ReplaceItemAsync(project, id, new PartitionKey(userId));

        return updated.Resource;
    }

    public async Task<Files?> GetFileAsync(string idProject, string idFile, string userId)
    {
        var project = await this.GetByIdAsync(idProject, userId);

        foreach(Files file in project.Files)
        {
            if(idFile == file.FileId)
            {
                return file;
            }
        }

        return null;
    }

    public async Task<Project?> DeleteFilesAsync(string idProject, Files file, string userId)
    {
        var response = await _container.ReadItemAsync<Project>(idProject, new PartitionKey(userId));

        var project = response.Resource;
        
        Files? removed = null;
        for(int i = 0; i < project.Files.Count; i++)
        {
            if(project.Files[i].FileId == file.FileId)
            {
                removed = project.Files[i];
                project.Files.RemoveAt(i);
                break;
            }
        }

        if(removed is null)
        {
            return null;
        }
        
        project.UpdatedAt = DateTime.UtcNow;

        var updated = await _container.ReplaceItemAsync(project, idProject, new PartitionKey(userId));
        return updated.Resource;
    }
}
