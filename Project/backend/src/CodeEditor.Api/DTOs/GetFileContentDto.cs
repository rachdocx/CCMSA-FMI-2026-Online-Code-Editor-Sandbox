using System;
using CodeEditor_Api.Models.Enums;

namespace CodeEditor_Api.DTOs;

public class GetFileContentDto
{
    public required string FileId {get; set;}
    public required string Name {get; set;}
    public required FileLanguage? Language {get; set;}

    public required string Content {get; set;}
}
