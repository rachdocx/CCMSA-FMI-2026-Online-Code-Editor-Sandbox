using System;
using Azure;
using CodeEditor_Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Azure.Cosmos;

namespace CodeEditor_Api.Repositories;

public class ProjectRepository
{
    private readonly Container _container;

    public ProjectRepository(CosmosClient cosmosClient)
    {
        _container = cosmosClient.GetContainer("CodeEditor", "Projects");
    }
    
    public async Task<Project> CreateAsync(Project project)
    {
        ItemResponse<Project> response = await _container.CreateItemAsync(project, new PartitionKey(project.UserId));

        return response.Resource;
    }

    public async Task<Project> GetByIdAsync(string id, string userId)
    {
        ItemResponse<Project> response = await _container.ReadItemAsync<Project>(id, new PartitionKey(userId));

        return response.Resource;
    }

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

    public async Task DeleteById(string id, string userId)
    {
        await _container.DeleteItemAsync<Project>(id, new PartitionKey(userId));
    }
}
