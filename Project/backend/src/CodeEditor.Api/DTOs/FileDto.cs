using System;
using CodeEditor_Api.Models.Enums;
namespace CodeEditor_Api.DTOs;

public class FileDto
{
    public required string FileId { get; set; }
    public required string Name { get; set; }
    public FileLanguage? Language { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
