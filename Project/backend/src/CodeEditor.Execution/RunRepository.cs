using Microsoft.Azure.Cosmos;

namespace CodeEditor.Execution;

public interface IRunStore
{
    Task<Run> GetAsync(string id, string userId);
    Task SaveAsync(Run run);
}

public class RunRepository : IRunStore
{
    private readonly Container _runs;

    public RunRepository(CosmosClient cosmosClient)
    {
        _runs = cosmosClient.GetContainer("CodeEditor", "Runs");
    }

    public async Task<Run> GetAsync(string id, string userId)
    {
        var response = await _runs.ReadItemAsync<Run>(id, new PartitionKey(userId));
        return response.Resource;
    }

    public Task CreateAsync(Run run)
    {
        return _runs.CreateItemAsync(run, new PartitionKey(run.UserId));
    }

    public Task SaveAsync(Run run)
    {
        return _runs.ReplaceItemAsync(run, run.Id, new PartitionKey(run.UserId));
    }
}
