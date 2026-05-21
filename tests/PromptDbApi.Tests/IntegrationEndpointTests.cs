using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class IntegrationEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public IntegrationEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OpenAiApiKeyCanBeConfiguredWithoutEchoingSecret()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", $"tenant_{Guid.NewGuid():N}");
        var apiKey = $"sk-test-{Guid.NewGuid():N}{Guid.NewGuid():N}";

        using var saveResponse = await client.PostAsJsonAsync(
            "/api/integrations/openai/api-key",
            new { apiKey });
        var saveJson = await JsonDocument.ParseAsync(await saveResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);
        Assert.True(saveJson.RootElement.GetProperty("configured").GetBoolean());
        Assert.Equal("tenant", saveJson.RootElement.GetProperty("source").GetString());
        Assert.DoesNotContain(apiKey, saveJson.RootElement.GetRawText());

        using var statusResponse = await client.GetAsync("/api/integrations/openai");
        var statusJson = await JsonDocument.ParseAsync(await statusResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.True(statusJson.RootElement.GetProperty("configured").GetBoolean());
        Assert.Equal("tenant", statusJson.RootElement.GetProperty("source").GetString());
        Assert.DoesNotContain(apiKey, statusJson.RootElement.GetRawText());

        using var deleteResponse = await client.DeleteAsync("/api/integrations/openai/api-key");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task OpenAiApiKeyRejectsInvalidSecretShape()
    {
        using var client = _factory.CreateClient();

        using var saveResponse = await client.PostAsJsonAsync(
            "/api/integrations/openai/api-key",
            new { apiKey = "not-a-key" });
        var saveJson = await JsonDocument.ParseAsync(await saveResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.BadRequest, saveResponse.StatusCode);
        Assert.Contains("OpenAI API key", saveJson.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task CodexStatusReturnsChatGptAccountWithoutSecrets()
    {
        using var client = CreateClientWithCodexService(new FakeCodexIntegrationService(
            new CodexIntegrationStatus(
                "codex",
                true,
                true,
                "chatgpt",
                "chatgpt",
                "user@example.com",
                "plus",
                null)));

        using var response = await client.GetAsync("/api/integrations/codex");
        var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(json.RootElement.GetProperty("available").GetBoolean());
        Assert.True(json.RootElement.GetProperty("configured").GetBoolean());
        Assert.Equal("chatgpt", json.RootElement.GetProperty("authMode").GetString());
        Assert.Equal("user@example.com", json.RootElement.GetProperty("email").GetString());
        Assert.DoesNotContain("access", json.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", json.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CodexDeviceCodeLoginReturnsVerificationDetails()
    {
        using var client = CreateClientWithCodexService(new FakeCodexIntegrationService(
            new CodexIntegrationStatus("codex", true, false, "none", null, null, null, null),
            new CodexLoginStartResponse(
                "chatgptDeviceCode",
                "login_123",
                null,
                "https://auth.openai.com/codex/device",
                "ABCD-1234")));

        using var response = await client.PostAsync("/api/integrations/codex/chatgpt/device-code/start", null);
        var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("chatgptDeviceCode", json.RootElement.GetProperty("type").GetString());
        Assert.Equal("login_123", json.RootElement.GetProperty("loginId").GetString());
        Assert.Equal("https://auth.openai.com/codex/device", json.RootElement.GetProperty("verificationUrl").GetString());
        Assert.Equal("ABCD-1234", json.RootElement.GetProperty("userCode").GetString());
    }

    private HttpClient CreateClientWithCodexService(ICodexIntegrationService codexIntegrationService)
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICodexIntegrationService>();
                services.AddSingleton(codexIntegrationService);
            });
        }).CreateClient();
    }

    private sealed class FakeCodexIntegrationService : ICodexIntegrationService
    {
        private readonly CodexIntegrationStatus _status;
        private readonly CodexLoginStartResponse? _loginStartResponse;

        public FakeCodexIntegrationService(
            CodexIntegrationStatus status,
            CodexLoginStartResponse? loginStartResponse = null)
        {
            _status = status;
            _loginStartResponse = loginStartResponse;
        }

        public Task<CodexIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(_status);
        }

        public Task<CodexLoginStartResponse> StartChatGptLoginAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(_loginStartResponse ?? throw new InvalidOperationException("No fake login configured."));
        }

        public Task<CodexLoginStartResponse> StartDeviceCodeLoginAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(_loginStartResponse ?? throw new InvalidOperationException("No fake login configured."));
        }

        public Task<CodexIntegrationStatus> SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken)
        {
            return Task.FromResult(_status);
        }

        public Task LogoutAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<CodexRateLimitStatus> GetRateLimitsAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(new CodexRateLimitStatus("codex", null));
        }

        public Task<QueryPlan> CreatePlanAsync(Dataset dataset, AskRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
