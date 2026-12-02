using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using CodeEditor_Api.Repositories;
using Microsoft.Azure.Cosmos;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Cosmos Db Endpoint and Key configuration
var endpoint = builder.Configuration["CosmosDb:Endpoint"];

var key = builder.Configuration["CosmosDb:Key"];

if (string.IsNullOrWhiteSpace(endpoint))
{
    throw new Exception("No cosmosdb endpoint");
}

if (string.IsNullOrWhiteSpace(key))
{
    throw new Exception("No cosmos db key");
}

// adding the dependency
var cosmosOptions = new CosmosClientOptions
{
    ConnectionMode = ConnectionMode.Gateway
};

builder.Services.AddSingleton(new CosmosClient(endpoint, key, cosmosOptions));
builder.Services.AddSingleton<ProjectRepository>();
if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Build().Run();
