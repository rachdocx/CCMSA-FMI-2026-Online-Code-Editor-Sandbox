using Newtonsoft.Json;

namespace CodeEditor.Execution;

public class Run
{
    [JsonProperty("id")]
    public required string Id { get; set; }

    [JsonProperty("userId")]
    public required string UserId { get; set; }

    public required string ProjectId { get; set; }
    public required string FileId { get; set; }
    public required string Language { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public RunStatus Status { get; set; } = RunStatus.Queued;
    public int? ExitCode { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }

    public static readonly TimeSpan QueueLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ExecutionLimit = TimeSpan.FromMinutes(3);

    public void ExpireIfDue(DateTimeOffset now)
    {
        if (now < ExpiresAt || Status is not (RunStatus.Queued or RunStatus.Running))
            return;

        Status = RunStatus.Expired;
        Error = "This run expired before a result was recorded.";
    }
}

public record RunJob(string RunId, string UserId, string Source)
{
    public const string QueueName = "run-jobs";
}
