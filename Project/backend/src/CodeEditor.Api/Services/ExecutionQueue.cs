using System.Text.Json;
using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;

namespace CodeEditor_Api.Services;

public class ExecutionQueue(ServiceBusSender sender)
{
    public Task EnqueueAsync(Run run, string source)
    {
        var job = new RunJob(run.Id, run.UserId, source);
        var messageBody = JsonSerializer.Serialize(job, JsonSerializerOptions.Web);

        var message = new ServiceBusMessage(messageBody)
        {
            MessageId = run.Id,
            TimeToLive = Run.QueueLifetime,
            ContentType = "application/json"
        };

        return sender.SendMessageAsync(message);
    }
}
