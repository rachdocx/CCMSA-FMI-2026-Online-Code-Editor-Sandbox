using CodeEditor_Api.Models;

namespace CodeEditor_Api.DTOs;

public class GetProjectDto
{
    public required string ProjectId { get; set; }
    public required string Name { get; set; }
    public List<FileDto> Files { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static GetProjectDto FromModel(Project project)
    {
        var fileDtos = new List<FileDto>();

        foreach (Files file in project.Files)
        {
            fileDtos.Add(new FileDto
            {
                FileId = file.FileId,
                Name = file.Name,
                Language = file.Language,
                CreatedAt = file.CreatedAt,
                UpdatedAt = file.UpdatedAt
            });
        }

        return new GetProjectDto
        {
            ProjectId = project.ProjectId,
            Name = project.Name,
            Files = fileDtos,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };
    }
}