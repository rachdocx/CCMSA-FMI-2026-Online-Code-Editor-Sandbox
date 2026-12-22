using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;
using CodeEditor.Worker.DTOs;
using Microsoft.Extensions.Logging;

namespace CodeEditor.Worker.Services;

// responsible for communication between the Worker and Azure Dynamic Sessions
public class SessionService
{   
    private const string SessionScope = "https://dynamicsessions.io/.default";
    private readonly HttpClient _httpClient;
    private readonly TokenCredential _azureCredential;
    private readonly ILogger<SessionService> _logger;

    public SessionService(HttpClient httpClient, TokenCredential azureCredential, ILogger<SessionService> logger)
    {
        _httpClient = httpClient;
        _azureCredential = azureCredential;
        _logger = logger;
    }

    public async Task<ExecutionResultDto> ExecuteAsync(string runId, string language, string source)
    {
        var authorization = await GetAuthorizationAsync();
        var timer = Stopwatch.StartNew();

        try
        {
            return await SendCodeAsync(runId, language, source, authorization);
        }
        finally
        {
            _logger.LogInformation("Session request for {RunId} took {Elapsed} ms", runId, timer.ElapsedMilliseconds);
            await StopSessionAsync(runId, authorization);
        }
    }

    private async Task<AuthenticationHeaderValue> GetAuthorizationAsync()
    {
        var scope = new TokenRequestContext([SessionScope]);

        var token = await _azureCredential.GetTokenAsync(scope, CancellationToken.None);

        return new AuthenticationHeaderValue("Bearer", token.Token);
    }

    private async Task<ExecutionResultDto> SendCodeAsync(string runId, string language, string source, AuthenticationHeaderValue authorization)
    {
        var url = $"/execute?identifier={runId}";
        var submission = new { language, source };
        TimeSpan? retryAfter = null;

        var retryTime = new[] { 0, 1, 2, 4};

        foreach (int seconds in retryTime)
        {
            if (retryAfter.HasValue)
            {
                // if azure specify how long to wait, wait that time
                await Task.Delay(retryAfter.Value);
            }
            else
            {
                // else wait the predefined seconds
                await Task.Delay(TimeSpan.FromSeconds(seconds));
            }

            // sending the run request to azure dynamic sessions
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = authorization;
            request.Content = JsonContent.Create(submission);

            using var response = await _httpClient.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var header = response.Headers.RetryAfter;
                if (header == null || !header.Delta.HasValue)
                {
                    retryAfter = null;
                    continue;
                }

                retryAfter = header.Delta.Value;
                if (retryAfter <= TimeSpan.FromSeconds(5))
                {
                    continue;
                }
            }

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<ExecutionResultDto>();

            if (result == null)
            {
                throw new InvalidOperationException("The runner returned no result.");
            }

            return result;
        }

        throw new HttpRequestException("The session pool is busy.", null, HttpStatusCode.TooManyRequests);
    }

    private async Task StopSessionAsync(string sessionId, AuthenticationHeaderValue authorization)
    {   
        // sending the request to terminate the container
        var url = $"/.management/stopSession?api-version=2025-02-02-preview&identifier={sessionId}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = authorization;

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        try
        {
            using var response = await _httpClient.SendAsync(request, timeout.Token);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Could not stop session {SessionId}", sessionId);
        }
    }
}
