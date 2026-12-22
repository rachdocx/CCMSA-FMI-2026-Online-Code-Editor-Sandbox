using Azure.Core;
using Azure.Identity;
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

builder.Services.AddSingleton<TokenCredential>(_ => configuration["Sessions:Credential"] switch
{
    "cli" => new AzureCliCredential(),
    null or "managedIdentity" => new ManagedIdentityCredential(
        ManagedIdentityId.FromUserAssignedClientId(configuration["AZURE_CLIENT_ID"]
            ?? throw new InvalidOperationException("Set AZURE_CLIENT_ID to the worker managed identity client ID."))),
    _ => throw new InvalidOperationException("Set Sessions:Credential to cli or managedIdentity.")
});
builder.Services.AddSingleton(services =>
{
    var endpoint = configuration["CosmosDb:Endpoint"];
    var key = configuration["CosmosDb:Key"];
    var options = new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway };
    return string.IsNullOrWhiteSpace(key)
        ? new CosmosClient(endpoint, services.GetRequiredService<TokenCredential>(), options)
        : new CosmosClient(endpoint, key, options);
});
builder.Services.AddSingleton<RunRepository>();
builder.Services.AddHttpClient<SessionService>(client =>
{
    var endpoint = configuration["Sessions:Endpoint"];
    if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || address.Scheme != "https")
        throw new InvalidOperationException("Set Sessions__Endpoint to the HTTPS pool management endpoint.");

    client.BaseAddress = address;
    client.Timeout = TimeSpan.FromSeconds(60);
    client.MaxResponseContentBufferSize = 256 * 1024;
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry().UseFunctionsWorkerDefaults().UseAzureMonitorExporter();
}

builder.Build().Run();
