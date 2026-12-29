using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;
using CodeEditor.Worker;
using CodeEditor.Worker.DTOs;
using CodeEditor.Worker.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class WorkerTests : IRunStore, IRunner
{
    private readonly Run _run = new()
    {
        Id = "123", UserId = "alice", ProjectId = "project", FileId = "file", Language = "Python",
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
    };
    private readonly RunJob _job = new("123", "alice", "print('hello')");
    private readonly List<RunStatus> _saved = new();
    private readonly RunWorker _worker;
    private bool _timedOut;
    private bool _fail;
    private bool _failSave;
    private int _calls;

    public WorkerTests()
    {
        _worker = new RunWorker(this, this, NullLogger<RunWorker>.Instance);
    }

    Task<Run> IRunStore.GetAsync(string id, string userId)
    {
        Assert.Equal(_run.Id, id);
        Assert.Equal(_run.UserId, userId);
        return Task.FromResult(_run);
    }

    Task IRunStore.SaveAsync(Run run)
    {
        if (_failSave && run.Status == RunStatus.Finished) throw new IOException("Cosmos unavailable");
        _saved.Add(run.Status);
        return Task.CompletedTask;
    }

    Task<ExecutionResultDto> IRunner.ExecuteAsync(string language, string source, CancellationToken token)
    {
        _calls++;
        token.ThrowIfCancellationRequested();
        if (_fail) throw new InvalidOperationException("Docker unavailable");
        if (_timedOut) return Task.FromResult(new ExecutionResultDto { TimedOut = true, ExitCode = null, Output = "" });
        return Task.FromResult(new ExecutionResultDto { TimedOut = false, ExitCode = 0, Output = language + source });
    }

    [Fact]
    public async Task SavesResultAndIgnoresCompletedRedelivery()
    {
        await _worker.ProcessRunAsync(_job, default);
        await _worker.ProcessRunAsync(_job, default);
        Assert.Equal(new[] { RunStatus.Running, RunStatus.Finished }, _saved);
        Assert.Equal(1, _calls);
        Assert.Equal("Python" + _job.Source, _run.Output);
        Assert.Equal(0, _run.ExitCode);
    }

    [Fact]
    public async Task ExpiresStaleMessagesWithoutRunning()
    {
        _run.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await _worker.ProcessRunAsync(_job, default);
        Assert.Equal(RunStatus.Expired, _run.Status);
        Assert.Equal(0, _calls);
    }

    [Fact]
    public async Task ShutdownLeavesJobForRedelivery()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _worker.ProcessRunAsync(_job, new CancellationToken(true)));
        Assert.Equal(RunStatus.Queued, _run.Status);
    }

    [Fact]
    public async Task RecordsTimeout()
    {
        _timedOut = true;
        await _worker.ProcessRunAsync(_job, default);
        Assert.Equal(RunStatus.TimedOut, _run.Status);
        Assert.Null(_run.ExitCode);
    }

    [Fact]
    public async Task RecordsDockerFailure()
    {
        _fail = true;
        await _worker.ProcessRunAsync(_job, default);
        Assert.Equal(RunStatus.Failed, _run.Status);
        Assert.DoesNotContain("Docker", _run.Error);
    }

    private sealed class TestReceiver : ServiceBusReceiver
    {
        public override ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public bool Completed { get; private set; }

        public override Task CompleteMessageAsync(ServiceBusReceivedMessage message, CancellationToken token = default)
        {
            Completed = true;
            return Task.CompletedTask;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CompletesMessageOnlyAfterSavingResult(bool failSave)
    {
        _failSave = failSave;
        await using var receiver = new TestReceiver();
        await using var client = new ServiceBusClient("example.servicebus.windows.net", new Azure.Identity.AzureCliCredential());
        await using var listener = new QueueListener(client, _worker, NullLogger<QueueListener>.Instance);
        var body = BinaryData.FromString("""{"runId":"123","userId":"alice","source":"print('hello')"}""");
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(body);
        var args = new ProcessMessageEventArgs(message, receiver, "test", default);
        if (failSave)
        {
            await Assert.ThrowsAsync<IOException>(() => listener.ProcessMessageAsync(args));
            Assert.False(receiver.Completed);
        }
        else
        {
            await listener.ProcessMessageAsync(args);
            Assert.True(receiver.Completed);
            Assert.Equal(RunStatus.Finished, _saved.Last());
        }
    }

    [Fact]
    public void RequiresIsolationWithoutPortOrHostMount()
    {
        var command = new DockerRunner("runner:test").CreateCommand("editor-run-test", "Python");
        foreach (var option in new[] { "--network=none", "--read-only", "--cap-drop=ALL",
                 "--user=10001:10001", "--pull=never", "--rm", "--memory=1g", "--cpus=1", "--pids-limit=128" })
            Assert.Contains(option, command.ArgumentList);
        Assert.DoesNotContain(command.ArgumentList, x => x.StartsWith("--publish") || x.StartsWith("--volume") || x.StartsWith("--mount"));
        Assert.True(command.RedirectStandardInput);
    }

}

[Trait("Category", "Sandbox")]
public class SandboxTests
{
    private sealed class SandboxFactAttribute : FactAttribute
    {
        public SandboxFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TEST_RUNNER_IMAGE")))
                Skip = "Requires Docker for Linux containers and TEST_RUNNER_IMAGE.";
        }
    }

    private sealed class SandboxTheoryAttribute : TheoryAttribute
    {
        public SandboxTheoryAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TEST_RUNNER_IMAGE")))
                Skip = "Requires Docker for Linux containers and TEST_RUNNER_IMAGE.";
        }
    }

    [SandboxTheory]
    [InlineData("Python", "print('hello')")]
    [InlineData("JavaScript", "console.log('hello')")]
    [InlineData("Java", "class Main { public static void main(String[] args) { System.out.println(\"hello\"); } }")]
    [InlineData("C", "#include <stdio.h>\nint main(){puts(\"hello\");}")]
    [InlineData("Cpp", "#include <iostream>\nint main(){std::cout << \"hello\";}")]
    public async Task SandboxExecutesLanguage(string language, string source)
    {
        var result = await Sandbox().ExecuteAsync(language, source, default);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal("hello", result.Output.Trim());
    }

    [SandboxFact]
    public async Task SandboxLimitsOutputAndReportsCompilerErrors()
    {
        var runner = Sandbox();
        var output = await runner.ExecuteAsync("Python", "print('a'*50000)", default);
        Assert.Equal(new string('a', 20000) + "\n[Output truncated]", output.Output);
        var failure = await runner.ExecuteAsync("C", "invalid code", default);
        Assert.NotEqual(0, failure.ExitCode);
        Assert.Contains("error", failure.Output);
    }

    [SandboxFact]
    public async Task PreservesSourceAndProgramExitCode()
    {
        var result = await Sandbox().ExecuteAsync("Python", """
            import sys
            print('$(echo literal) café', flush=True)
            print('error text', file=sys.stderr)
            sys.exit(125)
            """, default);

        Assert.Equal(125, result.ExitCode);
        Assert.Equal("$(echo literal) café\nerror text\n", result.Output);
        Assert.False(result.TimedOut);
    }

    [SandboxFact]
    public async Task SandboxStopsLongRunningCode()
    {
        var result = await Sandbox().ExecuteAsync("Python", "while True: pass", default);
        Assert.True(result.TimedOut);
    }

    private static DockerRunner Sandbox()
    {
        return new DockerRunner(Environment.GetEnvironmentVariable("TEST_RUNNER_IMAGE")
            ?? throw new InvalidOperationException("Set TEST_RUNNER_IMAGE to a local image for Docker integration tests."));
    }
}
