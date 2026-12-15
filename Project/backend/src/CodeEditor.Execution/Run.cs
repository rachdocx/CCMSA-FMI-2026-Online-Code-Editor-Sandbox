using Newtonsoft.Json;

namespace CodeEditor.Execution;

public class Run
{
    [JsonProperty("_etag")]
    public string ETag { get; private set; } = "";

    [JsonProperty("id")]
    public required string Id { get; set; }

    [JsonProperty("userId")]
    public required string UserId { get; set; }

    public required string ProjectId { get; set; }
    public required string FileId { get; set; }
    public required string Language { get; set; }
    public required string ContainerGroupName { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public RunStatus Status { get; set; } = RunStatus.Queued;
    public long? JobSequenceNumber { get; set; }
    public int? ExitCode { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }

    public static readonly TimeSpan QueueLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ExecutionLimit = TimeSpan.FromMinutes(3);

    public bool TryStart(long sequenceNumber, DateTimeOffset now)
    {
        if (IsTerminal || now >= ExpiresAt) return false;

        // Only a redelivery of this job may resume it. Keep the original deadline.
        if (Status == RunStatus.Running)
        {
            return JobSequenceNumber == sequenceNumber;
        }

        Status = RunStatus.Running;
        JobSequenceNumber = sequenceNumber;
        ExpiresAt = now + ExecutionLimit;
        return true;
    }

    public bool ExpireIfDue(DateTimeOffset now)
    {
        if (IsTerminal || now < ExpiresAt)
        {
            return false;
        }

        Status = RunStatus.Expired;
        Error = "This run expired before a result was recorded.";
        return true;
    }

    [JsonIgnore]
    public bool IsTerminal => Status is RunStatus.Finished or RunStatus.Failed or RunStatus.TimedOut or RunStatus.Expired;
}

public record RunJob(string RunId, string UserId, string Source)
{
    public const string QueueName = "run-jobs";
}
