using System;
using CodeEditor_Api.Models.Enums;

namespace CodeEditor_Api.DTOs;

public class CreateProjectDto
{
    public required string Name {get; set;}
}
