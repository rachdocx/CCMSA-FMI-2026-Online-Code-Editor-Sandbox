using Azure.Identity;
using CodeEditor.Execution;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using CodeEditor_Api.Repositories;

using Microsoft.Azure.Cosmos;
using Azure.Storage.Blobs;

// handling the token parsed from the frontend
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Validators;

using CodeEditor_Api.Auth;
using Azure.Messaging.ServiceBus;
using CodeEditor_Api.Services;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var audience = builder.Configuration["Entra:Audience"];
if (string.IsNullOrWhiteSpace(audience))
{
    throw new InvalidOperationException("Entra:Audience must be configured.");
}

const string authority = "https://login.microsoftonline.com/consumers/v2.0";
var issuerValidator = AadIssuerValidator.GetAadIssuerValidator(authority);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            IssuerValidator = issuerValidator.Validate,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true
        };
    });
// Service Bus for the runners
var serviceBusHost = builder.Configuration["ExecutionBus:fullyQualifiedNamespace"] ?? throw new InvalidOperationException("Set ExecutionBus__fullyQualifiedNamespace.");

builder.Services.AddSingleton(new ServiceBusClient(serviceBusHost, new DefaultAzureCredential(),
    new ServiceBusClientOptions
    {
        RetryOptions = new ServiceBusRetryOptions { TryTimeout = TimeSpan.FromSeconds(10), MaxRetries = 1 }
    }));
builder.Services.AddSingleton(services =>
    services.GetRequiredService<ServiceBusClient>().CreateSender(RunJob.QueueName));
builder.Services.AddSingleton<ExecutionQueue>();

var azureCredential = new DefaultAzureCredential();
var endpoint = builder.Configuration["CosmosDb:Endpoint"]
    ?? throw new InvalidOperationException("Set CosmosDb:Endpoint.");
var key = builder.Configuration["CosmosDb:Key"];
var cosmosOptions = new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway };
var cosmosClient = string.IsNullOrWhiteSpace(key)
    ? new CosmosClient(endpoint, azureCredential, cosmosOptions)
    : new CosmosClient(endpoint, key, cosmosOptions);

var blobConnectionString = builder.Configuration["BlobStorage:ConnectionString"];
var blobContainerName = builder.Configuration["BlobStorage:ContainerName"]
    ?? throw new InvalidOperationException("Set BlobStorage:ContainerName.");
BlobContainerClient blobContainer;
if (string.IsNullOrWhiteSpace(blobConnectionString))
{
    var serviceUri = builder.Configuration["BlobStorage:ServiceUri"]
        ?? throw new InvalidOperationException("Set BlobStorage:ServiceUri or BlobStorage:ConnectionString.");
    blobContainer = new BlobServiceClient(new Uri(serviceUri), azureCredential).GetBlobContainerClient(blobContainerName);
}
else
{
    blobContainer = new BlobContainerClient(blobConnectionString, blobContainerName);
    blobContainer.CreateIfNotExists();
}

builder.Services.AddSingleton(cosmosClient);
builder.Services.AddSingleton<ProjectRepository>();
builder.Services.AddSingleton<RunRepository>();
builder.Services.AddSingleton(blobContainer);
builder.Services.AddSingleton<FileStorageRepository>();

builder.UseMiddleware<JwtAuthMiddleware>();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Build().Run();
