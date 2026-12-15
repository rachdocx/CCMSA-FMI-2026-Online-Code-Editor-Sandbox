using System.Text;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerInstance;
using Azure.ResourceManager.ContainerInstance.Models;
using Azure.ResourceManager.Resources;
using CodeEditor.Worker.DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker.Services;

public class ContainerInstanceService
{
    private const string ExpiryTag = "code-editor-expires-at";
    private const string ContainerName = "runner";
    private const string WorkspacePath = "/workspace";
    private const int MaxOutputCharacters = 20_000;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly ArmClient _armClient;
    private readonly IConfiguration _configuration;
    private readonly ResourceGroupResource _resourceGroup;
    private readonly AzureLocation _location;
    private readonly ILogger<ContainerInstanceService> _logger;

    public ContainerInstanceService(ArmClient armClient, IConfiguration configuration, ILogger<ContainerInstanceService> logger)
    {
        _armClient = armClient;
        _configuration = configuration;
        _logger = logger;

        var subscriptionId = configuration["Aci:SubscriptionId"];
        var resourceGroupName = configuration["Aci:ResourceGroup"];
        var locationName = configuration["Aci:Location"];

        if (string.IsNullOrWhiteSpace(subscriptionId) || string.IsNullOrWhiteSpace(resourceGroupName) || string.IsNullOrWhiteSpace(locationName))
        {
            throw new InvalidOperationException("Set Aci:SubscriptionId, Aci:ResourceGroup, and Aci:Location in the Function App configuration.");
        }

        _location = new AzureLocation(locationName);
        _resourceGroup = armClient.GetResourceGroupResource(ResourceGroupResource.CreateResourceIdentifier(subscriptionId, resourceGroupName));
    }

    public async Task<ExecutionResultDto> RunCode(string sourceCode, string language, string groupName, DateTimeOffset expiresAt)
    {
        var entryFile = language switch
        {
            "Python" => "main.py",
            "C" => "main.c",
            "Cpp" => "main.cpp",
            "Java" => "Main.java",
            "JavaScript" => "main.js",
            _ => throw new InvalidOperationException("Unsupported runtime.")
        };

        var image = _configuration[$"{language}:Image"];
        var exec = _configuration[$"{language}:Execution"];
        
        if (string.IsNullOrWhiteSpace(image) || string.IsNullOrWhiteSpace(exec))
        {
            throw new InvalidOperationException($"Set {language}:Image and {language}:Execution in the Function App configuration.");
        }

        var args = JsonSerializer.Deserialize<string[]>(exec);
        if (args is not { Length: > 0 } || string.IsNullOrWhiteSpace(args[0]))
        {
            throw new InvalidOperationException($"The startup command for {language} must contain an executable.");
        }

        var volume = new ContainerVolume("source");
        volume.Secret.Add(entryFile, Convert.ToBase64String(Encoding.UTF8.GetBytes(sourceCode)));

        var container = new ContainerInstanceContainer(ContainerName)
        {
            Image = image,
            Resources = new ContainerResourceRequirements(new ContainerResourceRequestsContent(memoryInGB: 1.5, cpu: 1)),
            VolumeMounts = { new ContainerVolumeMount(volume.Name, WorkspacePath) { IsReadOnly = true } }
        };

        // Limit the command inside the container, independently of the worker.
        container.Command.Add("timeout");
        container.Command.Add("-k");
        container.Command.Add("2s");
        container.Command.Add("30s");
        
        foreach (var arg in args)
        {
            container.Command.Add(arg);
        }

        var groupData = new ContainerGroupData(_location, [container])
        {
            ContainerGroupOSType = ContainerInstanceOperatingSystemType.Linux,
            RestartPolicy = ContainerGroupRestartPolicy.Never,
            Tags = { [ExpiryTag] = expiresAt.ToString("O") },
            Volumes = { volume }
        };

        var subnetId = _configuration["Aci:SubnetId"];

        if (!string.IsNullOrWhiteSpace(subnetId))
        {
            groupData.SubnetIds.Add(new ContainerGroupSubnetId(new ResourceIdentifier(subnetId)));
        }

        var group = GetContainerGroup(groupName);

        ArmOperation<ContainerGroupResource>? provisioning = null;
        try
        {
            await group.GetAsync();
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            if (DateTimeOffset.UtcNow >= expiresAt)
            {
                throw new TimeoutException();
            }
            provisioning = await _resourceGroup.GetContainerGroups().CreateOrUpdateAsync(WaitUntil.Started, groupName, groupData);
        }

        while (DateTimeOffset.UtcNow < expiresAt)
        {
            if (provisioning is { HasCompleted: false })
            {
                await Task.Delay(PollInterval);
                await provisioning.UpdateStatusAsync();
                continue;
            }

            var response = await group.GetAsync();
            var state = response.Value.Data.Containers[0].InstanceView?.CurrentState;
            if (state?.State == "Terminated" && state.ExitCode is int exitCode)
            {
                if (exitCode == 124)
                {
                    throw new TimeoutException();
                }

                var logs = await group.GetContainerLogsAsync(ContainerName);
                var output = logs.Value.Content ?? string.Empty;
                if (output.Length > MaxOutputCharacters)
                {
                    output = "[Earlier output omitted]\n" + output[^MaxOutputCharacters..];
                }

                return new ExecutionResultDto
                {
                    ExitCode = exitCode,
                    Output = output
                };
            }

            if (response.Value.Data.InstanceView?.State is "Failed" or "Succeeded" or "Stopped")
            {
                throw new InvalidOperationException("The Azure container finished without reporting an exit code.");
            }

            await Task.Delay(PollInterval);
        }

        throw new TimeoutException("The Azure container run timed out.");
    }

    private ContainerGroupResource GetContainerGroup(string groupName)
    {
        return _armClient.GetContainerGroupResource(ContainerGroupResource.CreateResourceIdentifier(
            _resourceGroup.Id.SubscriptionId, _resourceGroup.Id.Name, groupName));
    }

    // A worker can crash after provisioning and never receive the message again.
    public async Task DeleteExpiredGroupsAsync()
    {
        await foreach (var group in _resourceGroup.GetContainerGroups().GetAllAsync())
        {
            if (group.Data.Name.StartsWith("code-run-", StringComparison.Ordinal) &&
                group.Data.Tags.TryGetValue(ExpiryTag, out var value) &&
                DateTimeOffset.TryParseExact(value, "O", null, System.Globalization.DateTimeStyles.None, out var expiry) &&
                expiry <= DateTimeOffset.UtcNow)
            {
                await DeleteGroupAsync(group.Data.Name);
            }
        }
    }

    public async Task DeleteGroupAsync(string groupName)
    {
        try
        {
            await GetContainerGroup(groupName).DeleteAsync(WaitUntil.Started);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Provisioning failed before Azure created the group.
        }
        catch (RequestFailedException ex)
        {
            _logger.LogWarning("Azure could not delete container group {GroupName}. Status {Status}.", groupName, ex.Status);
        }
        catch (AuthenticationFailedException)
        {
            _logger.LogWarning("Azure authentication failed while cleaning up container group {GroupName}.", groupName);
        }
    }
}
