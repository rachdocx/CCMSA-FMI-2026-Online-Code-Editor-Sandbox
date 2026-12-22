using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Core;
using CodeEditor.Execution;
using CodeEditor.Worker.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class SessionTests
{
    private readonly Run run = new()
    {
        Id = "123", UserId = "alice", ProjectId = "project", FileId = "file", Language = "Python",
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(3)
    };

    [Theory]
    [InlineData(RunStatus.Queued, RunStatus.Expired)]
    [InlineData(RunStatus.Running, RunStatus.Expired)]
    [InlineData(RunStatus.Finished, RunStatus.Finished)]
    [InlineData(RunStatus.Failed, RunStatus.Failed)]
    public void ExpiryOnlyAffectsPendingRuns(RunStatus status, RunStatus expected)
    {
        run.Status = status;
        run.ExpireIfDue(run.ExpiresAt);
        Assert.Equal(expected, run.Status);
    }

    [Theory]
    [InlineData("Python")]
    [InlineData("JavaScript")]
    [InlineData("C")]
    [InlineData("Cpp")]
    [InlineData("Java")]
    public async Task SubmitsOnceAndStopsSameSession(string language)
    {
        run.Language = language;
        var handler = new PoolHandler();
        var result = await Service(handler).ExecuteAsync(run.Id, run.Language, "example");
        Assert.Equal(0, result.ExitCode);
        Assert.Equal("ok", result.Output);
        Assert.Equal(language, handler.Language);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task TimeoutStillStopsSession()
    {
        var handler = new PoolHandler { Timeout = true };
        var result = await Service(handler).ExecuteAsync(run.Id, run.Language, "example");
        Assert.True(result.TimedOut);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task BusyPoolRetriesSameRun()
    {
        var handler = new PoolHandler { Busy = true };
        var result = await Service(handler).ExecuteAsync(run.Id, run.Language, "example");
        Assert.Equal("ok", result.Output);
        Assert.Equal(3, handler.Requests);
    }

    private static SessionService Service(PoolHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://pool.example/") };
        return new SessionService(client, new Credential(), NullLogger<SessionService>.Instance);
    }

    private class Credential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext context, CancellationToken token)
        {
            Assert.Equal("https://dynamicsessions.io/.default", Assert.Single(context.Scopes));
            return new AccessToken("test", DateTimeOffset.UtcNow.AddHours(1));
        }

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext context, CancellationToken token)
            => new(GetToken(context, token));
    }

    private class PoolHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public string? Language { get; private set; }
        public bool Busy { get; init; }
        public bool Timeout { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("Bearer test", request.Headers.Authorization?.ToString());
            Assert.Equal(HttpMethod.Post, request.Method);
            if (++Requests == (Busy ? 3 : 2))
            {
                Assert.Equal("/.management/stopSession?api-version=2025-02-02-preview&identifier=123", request.RequestUri!.PathAndQuery);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }
            Assert.Equal("/execute?identifier=123", request.RequestUri!.PathAndQuery);
            if (Busy && Requests == 1)
            {
                var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
                response.Headers.RetryAfter = new(TimeSpan.Zero);
                return response;
            }
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(token);
            Assert.Equal("example", body.GetProperty("source").GetString());
            Language = body.GetProperty("language").GetString();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { output = "ok", exitCode = 0, timedOut = Timeout })
            };
        }
    }
}
