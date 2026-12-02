using System;
using CodeEditor_Api.Models.Enums;

namespace CodeEditor_Api.DTOs;

public class CreateProjectDto
{
    public string? Name {get; set;}
    public ProjectLanguage Language {get; set;}
}
