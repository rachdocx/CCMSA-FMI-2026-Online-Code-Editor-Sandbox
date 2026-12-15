namespace CodeEditor.Worker.DTOs;

public class ExecutionResultDto
{
    public int? ExitCode { get; init; }
    public string Output { get; init; } = string.Empty;
}
