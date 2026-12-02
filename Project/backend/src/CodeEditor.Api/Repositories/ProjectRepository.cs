using System;
using Azure;
using CodeEditor_Api.Models;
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
}
