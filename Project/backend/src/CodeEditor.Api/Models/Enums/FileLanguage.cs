namespace CodeEditor_Api.Models.Enums;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
[Newtonsoft.Json.JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
public enum FileLanguage
{
    Python,
    C,
    Cpp,
    Java,
    JavaScript
}
