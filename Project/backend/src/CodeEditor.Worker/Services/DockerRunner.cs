using System.Diagnostics;
using System.Text.Json;
using CodeEditor.Worker.DTOs;

namespace CodeEditor.Worker.Services;

public interface IRunner
{
    Task<ExecutionResultDto> ExecuteAsync(string language, string source, CancellationToken token);
}

public sealed class DockerRunner : IRunner
{
    private readonly string _image;

    public DockerRunner(string image)
    {
        _image = image;
    }

    internal ProcessStartInfo CreateCommand(string name)
    {
        return new ProcessStartInfo("docker")
        {
            ArgumentList =
            {
                "run", "--rm", "--interactive", "--pull=never", "--name", name,
                "--network=none", "--read-only",
                "--user=10001:10001", "--cap-drop=ALL", "--security-opt=no-new-privileges",
                "--cpus=1", "--memory=1g", "--memory-swap=1g", "--pids-limit=128",
                "--tmpfs=/workspace:rw,exec,nosuid,nodev,size=64m,uid=10001,gid=10001",
                "--tmpfs=/tmp:rw,noexec,nosuid,nodev,size=64m,mode=1777",
                "--log-driver=none", _image
            },
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
    }

    public async Task<ExecutionResultDto> ExecuteAsync(string language, string source, CancellationToken token)
    {
        string name = "editor-run-" + Guid.NewGuid().ToString("N");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(50));
        using var docker = Process.Start(CreateCommand(name))!;
        try
        {
            var error = docker.StandardError.ReadToEndAsync(deadline.Token);
            var output = ReadResultAsync(docker.StandardOutput, deadline.Token);
            await docker.StandardInput.WriteAsync(JsonSerializer.Serialize(new { language, source }).AsMemory(), deadline.Token);
            docker.StandardInput.Close();
            var json = await output;
            await docker.WaitForExitAsync(deadline.Token);
            var diagnostic = await error;
            if (docker.ExitCode != 0)
                throw new InvalidOperationException($"Docker exited with {docker.ExitCode}. {diagnostic}");

            var result = JsonSerializer.Deserialize<ExecutionResultDto>(json, JsonSerializerOptions.Web);
            if (result is null) throw new InvalidDataException("Missing runner result.");
            return result;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return new ExecutionResultDto { ExitCode = null, TimedOut = true, Output = "" };
        }
        finally
        {
            // Killing the client alone can leave a container running in the daemon.
            if (!docker.HasExited)
            {
                docker.Kill(entireProcessTree: true);
                using var cleanup = Process.Start("docker", $"rm -f {name}")!;
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await cleanup.WaitForExitAsync(timeout.Token);
            }
        }
    }

    private static async Task<string> ReadResultAsync(StreamReader reader, CancellationToken token)
    {
        // JSON escapes can expand the runner's 20,000 characters.
        var buffer = new char[128 * 1024];
        int length = await reader.ReadBlockAsync(buffer.AsMemory(), token);
        if (length == buffer.Length) throw new InvalidDataException("Runner output exceeded the limit.");
        return new string(buffer, 0, length);
    }
}
