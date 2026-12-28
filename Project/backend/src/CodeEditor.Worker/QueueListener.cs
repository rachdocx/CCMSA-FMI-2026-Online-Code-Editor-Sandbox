using System.Text.Json;
using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker;

public sealed class QueueListener : BackgroundService
{
    private readonly ServiceBusClient _client;
    private readonly RunWorker _worker;
    private readonly ILogger<QueueListener> _logger;

    public QueueListener(ServiceBusClient client, RunWorker worker, ILogger<QueueListener> logger)
    {
        _client = client;
        _worker = worker;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 1,
            AutoCompleteMessages = false
        };
        await using var processor = _client.CreateProcessor(RunJob.QueueName, options);
        processor.ProcessMessageAsync += ProcessMessageAsync;
        processor.ProcessErrorAsync += LogErrorAsync;
        await processor.StartProcessingAsync(stoppingToken);
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        finally
        {
            await processor.StopProcessingAsync();
        }
    }

    internal async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var job = args.Message.Body.ToObjectFromJson<RunJob>(JsonSerializerOptions.Web);
        if (job is null) throw new JsonException("Missing job.");

        await _worker.ProcessRunAsync(job, args.CancellationToken);
        await args.CompleteMessageAsync(args.Message);
    }

    private Task LogErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error during {Operation}", args.ErrorSource);
        return Task.CompletedTask;
    }
}
