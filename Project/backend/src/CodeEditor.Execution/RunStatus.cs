using System.Text.Json;
using System.Text.Json.Serialization;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace CodeEditor.Execution;

[Newtonsoft.Json.JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
[JsonConverter(typeof(RunStatusJsonConverter))]
public enum RunStatus
{
    Queued,
    Running,
    Finished,
    Failed,
    TimedOut,
    Expired
}

internal sealed class RunStatusJsonConverter() : JsonStringEnumConverter<RunStatus>(JsonNamingPolicy.CamelCase, allowIntegerValues: false);
