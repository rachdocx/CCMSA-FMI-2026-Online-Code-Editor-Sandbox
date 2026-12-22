#:sdk Microsoft.NET.Sdk.Web
#:property TargetFramework=net10.0
#:property PublishAot=false
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1024 * 1024);
var app = builder.Build();

var sessionLock = new object();
bool sessionUsed = false;


app.MapPost("/execute", async (Submission job, CancellationToken disconnected) =>
{
    if (job.Source is null) 
        return Results.BadRequest();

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
            return Results.BadRequest();
    }

    // ensures only one request can enter this block ar a time
    lock (sessionLock)
    {
        if (sessionUsed)
        {
            return Results.Conflict();
        }

        sessionUsed = true;
    }

    await File.WriteAllTextAsync("/workspace/" + fileName, job.Source, disconnected);
    return await RunProgramAsync(command, disconnected);
});
app.Run();

static async Task<IResult> RunProgramAsync(string command, CancellationToken disconnected)
{
    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(disconnected);
    deadline.CancelAfter(TimeSpan.FromSeconds(30));

    // starts the process
    using var process = StartAsSubmissionUser(command);

    try
    {
        // pulling the standard output of the function
        var output = await ReadOutputAsync(process.StandardOutput, deadline.Token);
        await process.WaitForExitAsync(deadline.Token);

        var dto = new ExecutionResultDto{
          ExitCode = process.ExitCode,
          Output = output,
          TimedOut = false
        };

        return Results.Ok(dto);
    }
    catch (OperationCanceledException) when (!disconnected.IsCancellationRequested)
    {
        var dto = new ExecutionResultDto
        {
          ExitCode = null,
          Output = "",
          TimedOut = true  
        };

        return Results.Ok(dto);
    }
    finally
    {
        // we kill the process the user submitted
        using var cleanup = Process.Start("/usr/bin/pkill", "-KILL -u submission")!;
        await cleanup.WaitForExitAsync();
    }
}

// starts the process in the container with the privliges of the restriced user 
// called submission that our docker file creates

static Process StartAsSubmissionUser(string command)
{
    var start = new ProcessStartInfo("/usr/bin/setpriv")
    {
        WorkingDirectory = "/workspace",
        ArgumentList = { "--reuid=submission", "--regid=submission", "--clear-groups", "--no-new-privs", "/bin/sh", "-c", "exec </dev/null 2>&1; " + command },
        RedirectStandardOutput = true
    };

    start.Environment.Clear();
    start.Environment["PATH"] = "/usr/bin:/bin";
    start.Environment["HOME"] = "/workspace";
    start.Environment["LANG"] = "C.UTF-8";

    return Process.Start(start)!;
}

// returns the standard output of the process, and validates it to not exceed a 20.000 characters limit 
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

public class ExecutionResultDto
{
    public int? ExitCode {get; set;}
    public string Output {get; set;} = "";
    public bool TimedOut {get; set;}
}