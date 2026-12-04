using System.Text.Json.Serialization;
namespace CodeEditor_Api.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FileLanguage
{
    Python,
    C,
    Cpp,
    Java,
    JavaScript
}
