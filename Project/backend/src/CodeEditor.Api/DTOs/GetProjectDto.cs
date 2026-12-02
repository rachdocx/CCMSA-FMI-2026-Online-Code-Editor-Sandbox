using System;
using CodeEditor_Api.Models.Enums;
namespace CodeEditor_Api.DTOs;

public class GetProjectDto
{
    public  string? ProjectId {get; set;} 
    public string? UserId {get; set;}
    public  string? Name {get; set;}
    public ProjectLanguage Language {get; set;}
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}

}
