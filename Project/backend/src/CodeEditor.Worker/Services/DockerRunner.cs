using System.Diagnostics;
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

    internal ProcessStartInfo CreateCommand(string name, string language)
    {
        // Only fixed commands go to the shell. Source arrives separately on stdin.
        string command;
        switch (language)
        {
            case "Python":
                command = "cat > main.py && exec python3 main.py";
                break;
            case "JavaScript":
                command = "cat > main.js && exec node main.js";
                break;
            case "Java":
                command = "cat > Main.java && exec java -Xmx256m Main.java";
                break;
            case "C":
                command = "cat > main.c && gcc main.c -o main && exec ./main";
                break;
            case "Cpp":
                command = "cat > main.cpp && g++ main.cpp -o main && exec ./main";
                break;
            default:
                throw new ArgumentException("Unsupported language.", nameof(language));
        }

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
                "--log-driver=none", _image,
                "/bin/sh", "-c", "exec 2>&1; " + command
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
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        using var docker = Process.Start(CreateCommand(name, language))!;
        try
        {
            // The shell combines program output and errors. Docker diagnostics stay separate.
            var diagnostics = ReadOutputAsync(docker.StandardError, deadline.Token);
            var output = ReadOutputAsync(docker.StandardOutput, deadline.Token);
            await docker.StandardInput.WriteAsync(source.AsMemory(), deadline.Token);
            docker.StandardInput.Close();
            await docker.WaitForExitAsync(deadline.Token);

            string error = await diagnostics;
            if (docker.ExitCode != 0 && error.Length > 0)
                throw new InvalidOperationException($"Docker exited with {docker.ExitCode}. {error}");

            return new ExecutionResultDto
            {
                ExitCode = docker.ExitCode,
                Output = await output,
                TimedOut = false
            };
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

    private static async Task<string> ReadOutputAsync(StreamReader reader, CancellationToken token)
    {
        var buffer = new char[20_000];
        int count = await reader.ReadBlockAsync(buffer.AsMemory(), token);
        string output = new string(buffer, 0, count);

        // Drain excess output so a full pipe cannot block the container.
        bool truncated = false;
        while (await reader.ReadAsync(buffer.AsMemory(), token) > 0)
            truncated = true;

        if (truncated)
            return output + "\n[Output truncated]";

        return output;
    }
}
