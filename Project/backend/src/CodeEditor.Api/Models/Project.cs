using Newtonsoft.Json;
namespace CodeEditor_Api.Models;

public class Project
{
    [JsonProperty("id")]
    public required String ProjectId {get; set;} = Guid.NewGuid().ToString();
    public required String UserId {get; set;}
    public required String Name {get; set;}
    public List<Files> Files{get; set;} = new();
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}
}
