using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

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
}
