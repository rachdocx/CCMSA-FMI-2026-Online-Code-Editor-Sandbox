using CodeEditor_Api.Models.Enums;
using Newtonsoft.Json;
namespace CodeEditor_Api.Models;
public class Files
{
    [JsonProperty("id")]
    public required String FileId {get; set;} = Guid.NewGuid().ToString();
    public required String Name {get; set;}
    public required String BlobName {get; set;}
    public required FileLanguage Language {get; set;}
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}
}
