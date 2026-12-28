#:property TargetFramework=net10.0
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;

var job = await JsonSerializer.DeserializeAsync<Submission>(Console.OpenStandardInput(), JsonSerializerOptions.Web);
if (job is null) throw new InvalidDataException("Missing submission.");

var result = await ExecuteAsync(job);
Console.Write(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));

static async Task<ExecutionResultDto> ExecuteAsync(Submission job)
{
    string fileName;
    string command;

    switch (job.Language)
    {
        case "Python":
            fileName = "main.py";
            command = "python3 main.py";
            break;

        case "JavaScript":
            fileName = "main.js";
            command = "node main.js";
            break;

        case "Java":
            fileName = "Main.java";
            command = "java -Xmx256m Main.java";
            break;

        case "C":
            fileName = "main.c";
            command = "gcc main.c -o main && ./main";
            break;

        case "Cpp":
            fileName = "main.cpp";
            command = "g++ main.cpp -o main && ./main";
            break;

        default:
            throw new ArgumentException("Unsupported language.");
    }

    await File.WriteAllTextAsync(fileName, job.Source);
    var start = new ProcessStartInfo("/bin/sh")
    {
        ArgumentList = { "-c", "exec </dev/null 2>&1; " + command },
        RedirectStandardOutput = true
    };

    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    using var process = Process.Start(start)!;
    try
    {
        string output = await ReadOutputAsync(process.StandardOutput, deadline.Token);
        await process.WaitForExitAsync(deadline.Token);
        return new ExecutionResultDto(process.ExitCode, output, false);
    }
    catch (OperationCanceledException)
    {
        if (!process.HasExited) process.Kill(entireProcessTree: true);
        return new ExecutionResultDto(null, "", true);
    }
}

static async Task<string> ReadOutputAsync(StreamReader reader, CancellationToken token)
{
    var buffer = new char[20_000];
    int count = await reader.ReadBlockAsync(buffer, token);
    string output = new string(buffer, 0, count);

    bool truncated = false;

    while (await reader.ReadAsync(buffer, token) > 0)
    {
        truncated = true;
    }

    if (truncated)
    {
        return output + "\n[Output truncated]";
    }

    return output;
}

record Submission(string Language, string Source);
record ExecutionResultDto(int? ExitCode, string Output, bool TimedOut);
