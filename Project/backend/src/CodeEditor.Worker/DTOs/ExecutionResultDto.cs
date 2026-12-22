namespace CodeEditor.Worker.DTOs;

public class ExecutionResultDto
{
    public required int? ExitCode { get; init; }
    public required string Output { get; init; }
    public required bool TimedOut { get; init; }
}
