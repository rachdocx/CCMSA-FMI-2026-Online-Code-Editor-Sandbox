using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Azure.Monitor.OpenTelemetry.Exporter;
using CodeEditor.Execution;
using CodeEditor.Worker;
using CodeEditor.Worker.Services;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Resources;

var builder = Host.CreateApplicationBuilder(args);
var config = builder.Configuration;
var clientId = config["AZURE_CLIENT_ID"] ?? throw new InvalidOperationException("Set AZURE_CLIENT_ID.");
var credential = new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(clientId));
var bus = config["ExecutionBus:fullyQualifiedNamespace"] ?? throw new InvalidOperationException("Set ExecutionBus__fullyQualifiedNamespace.");
var cosmos = config["CosmosDb:Endpoint"] ?? throw new InvalidOperationException("Set CosmosDb__Endpoint.");
var image = config["Runner:Image"] ?? throw new InvalidOperationException("Set Runner__Image.");

builder.Services.AddSingleton(_ => new ServiceBusClient(bus, credential));
builder.Services.AddSingleton(_ => new CosmosClient(cosmos, credential,
    new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway }));
builder.Services.AddSingleton<IRunStore, RunRepository>();
builder.Services.AddSingleton<IRunner>(new DockerRunner(image));
builder.Services.AddSingleton<RunWorker>();
builder.Services.AddHostedService<QueueListener>();
builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(75));

if (!string.IsNullOrEmpty(config["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("CodeEditor.Worker"))
        .UseAzureMonitorExporter(options => options.Credential = credential);
}

await builder.Build().RunAsync();
