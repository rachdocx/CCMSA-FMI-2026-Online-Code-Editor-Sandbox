using System.Text.Json;
using Azure.Messaging.ServiceBus;
using CodeEditor.Execution;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker;

public sealed class QueueListener : IHostedService, IAsyncDisposable
{
    private readonly ServiceBusProcessor _processor;
    private readonly RunWorker _worker;
    private readonly ILogger<QueueListener> _logger;

    public QueueListener(ServiceBusClient client, RunWorker worker, ILogger<QueueListener> logger)
    {
        _worker = worker;
        _logger = logger;
        _processor = client.CreateProcessor(RunJob.QueueName, new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 1,
            AutoCompleteMessages = false
        });
        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += LogErrorAsync;
    }

    public Task StartAsync(CancellationToken token) => _processor.StartProcessingAsync(token);

    public Task StopAsync(CancellationToken token) => _processor.StopProcessingAsync(token);

    public ValueTask DisposeAsync() => _processor.DisposeAsync();

    internal async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var job = args.Message.Body.ToObjectFromJson<RunJob>(JsonSerializerOptions.Web);
        if (job is null) throw new JsonException("Missing job.");

        var wait = DateTimeOffset.UtcNow - args.Message.EnqueuedTime;
        _logger.LogInformation("Received run {RunId} after {QueueMs} ms in Service Bus, delivery {DeliveryCount}",
            job.RunId, Math.Max(0, (long)wait.TotalMilliseconds), args.Message.DeliveryCount);

        try
        {
            await _worker.ProcessRunAsync(job, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex) when (!args.CancellationToken.IsCancellationRequested)
        {
            _logger.LogError("Could not process or acknowledge run {RunId}. Error type {ErrorType}",
                job.RunId, ex.GetType().Name);
            throw;
        }
    }

    private Task LogErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error during {Operation}", args.ErrorSource);
        return Task.CompletedTask;
    }
}
