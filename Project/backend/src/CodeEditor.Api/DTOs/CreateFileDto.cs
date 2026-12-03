using System;
using CodeEditor_Api.Models.Enums;

namespace CodeEditor_Api.DTOs;

public class CreateFileDto
{
    public required string Name {get; set;}
    public FileLanguage Language {get; set;}
}
