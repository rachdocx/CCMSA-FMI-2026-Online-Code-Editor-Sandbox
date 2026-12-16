using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using CodeEditor.Execution;
using Microsoft.Azure.Cosmos;
using CodeEditor.Worker.Services;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;


var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var configuration = builder.Configuration;

builder.Services.AddSingleton<TokenCredential>(_ => configuration["Aci:Credential"] switch
{
    "cli" => new AzureCliCredential(),
    null or "managedIdentity" => new ManagedIdentityCredential(
        ManagedIdentityId.FromUserAssignedClientId(configuration["AZURE_CLIENT_ID"]
            ?? throw new InvalidOperationException("Set AZURE_CLIENT_ID to the worker managed identity client ID."))),
    _ => throw new InvalidOperationException("Set Aci:Credential to cli or managedIdentity.")
});
builder.Services.AddSingleton(services => new ArmClient(
    services.GetRequiredService<TokenCredential>(),
    configuration["Aci:SubscriptionId"] ?? throw new InvalidOperationException("Set Aci:SubscriptionId."),
    new ArmClientOptions
    {
        Retry = { NetworkTimeout = TimeSpan.FromSeconds(20), MaxRetries = 1 }
    }));
builder.Services.AddSingleton(services =>
{
    var endpoint = configuration["CosmosDb:Endpoint"]
        ?? throw new InvalidOperationException("Set CosmosDb:Endpoint.");
    var key = configuration["CosmosDb:Key"];
    var options = new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway };
    return string.IsNullOrWhiteSpace(key)
        ? new CosmosClient(endpoint, services.GetRequiredService<TokenCredential>(), options)
        : new CosmosClient(endpoint, key, options);
});
builder.Services.AddSingleton<RunRepository>();
builder.Services.AddSingleton<ContainerInstanceService>();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Build().Run();
