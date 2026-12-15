using System.Net;
using Microsoft.Azure.Cosmos;

namespace CodeEditor.Execution;

public class RunRepository(CosmosClient cosmosClient)
{
    private readonly Container _runs = cosmosClient.GetContainer("CodeEditor", "Runs");

    public async Task<ItemResponse<Run>?> GetAsync(string id, string userId)
    {
        try
        {
            return await _runs.ReadItemAsync<Run>(id, new PartitionKey(userId));
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound && ex.SubStatusCode == 0)
        {
            await _runs.ReadContainerAsync();
            return null;
        }
    }

    public Task<ItemResponse<Run>> CreateAsync(Run run)
    {
        return _runs.CreateItemAsync(run, new PartitionKey(run.UserId));
    }

    // A message can expire in Service Bus without ever reaching the worker.
    public async Task ExpirePendingRunsAsync()
    {
        using var query = _runs.GetItemQueryIterator<Run>("SELECT * FROM c WHERE c.Status IN ('queued', 'running')");

        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync();
            foreach (var run in page)
            {
                if (run.ExpireIfDue(DateTimeOffset.UtcNow))
                {
                    await TryReplaceAsync(run, run.ETag);
                }
            }
        }
    }

    public async Task<ItemResponse<Run>?> TryReplaceAsync(Run run, string etag)
    {
        try
        {
            return await _runs.ReplaceItemAsync(run, run.Id, new PartitionKey(run.UserId),
                new ItemRequestOptions { IfMatchEtag = etag });
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            // Another worker already updated this run.
            return null;
        }
    }
}
