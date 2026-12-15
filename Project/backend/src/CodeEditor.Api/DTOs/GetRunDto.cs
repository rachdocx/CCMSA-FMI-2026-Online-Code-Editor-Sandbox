using CodeEditor.Execution;

namespace CodeEditor_Api.DTOs;

public class GetRunDto
{
    public required string RunId { get; set; }
    public required RunStatus Status { get; set; }
    public int? ExitCode { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }
}
