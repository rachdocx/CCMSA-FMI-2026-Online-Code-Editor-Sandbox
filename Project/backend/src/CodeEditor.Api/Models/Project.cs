using System;
using CodeEditor_Api.Models.Enums;
using Newtonsoft.Json;
namespace CodeEditor_Api.Models;

public class Project
{
    [JsonProperty("id")]
    public required String ProjectId {get; set;} = Guid.NewGuid().ToString();
    public required String UserId {get; set;}
    public required String Name {get; set;}
    public ProjectLanguage Language {get; set;}
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}
}
