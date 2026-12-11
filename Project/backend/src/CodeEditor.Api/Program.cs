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


// blob storage connection for files
var blobConnectionString = builder.Configuration["BlobStorage:ConnectionString"];
var blobContainerName = builder.Configuration["BlobStorage:ContainerName"];

if (string.IsNullOrWhiteSpace(blobConnectionString))
{
    throw new Exception("No blob storage connection string");
}

var blobContainer = new BlobContainerClient(blobConnectionString, blobContainerName);
blobContainer.CreateIfNotExists();

builder.Services.AddSingleton(new CosmosClient(endpoint, key, cosmosOptions));
builder.Services.AddSingleton<ProjectRepository>();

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
