using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Endpoints;

public static class IntegrationEndpoints
{
    public static IEndpointRouteBuilder MapIntegrationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/integrations");

        group.MapGet("/openai", GetOpenAiStatus);
        group.MapPost("/openai/api-key", SaveOpenAiApiKey);
        group.MapDelete("/openai/api-key", DeleteOpenAiApiKey);

        return endpoints;
    }

    private static IResult GetOpenAiStatus(
        HttpRequest request,
        OpenAiApiKeyStore keyStore,
        IConfiguration configuration)
    {
        return Results.Ok(BuildStatus(request, keyStore, configuration));
    }

    private static IResult SaveOpenAiApiKey(
        SaveOpenAiApiKeyRequest body,
        HttpRequest request,
        OpenAiApiKeyStore keyStore,
        IConfiguration configuration)
    {
        if (!LooksLikeOpenAiApiKey(body.ApiKey))
        {
            return Results.BadRequest(new { error = "OpenAI API key must start with 'sk-' and be at least 20 characters." });
        }

        keyStore.SetTenantKey(GetTenantId(request), body.ApiKey.Trim());

        return Results.Ok(BuildStatus(request, keyStore, configuration));
    }

    private static IResult DeleteOpenAiApiKey(
        HttpRequest request,
        OpenAiApiKeyStore keyStore)
    {
        keyStore.ClearTenantKey(GetTenantId(request));
        return Results.NoContent();
    }

    private static OpenAiIntegrationStatus BuildStatus(
        HttpRequest request,
        OpenAiApiKeyStore keyStore,
        IConfiguration configuration)
    {
        var resolution = keyStore.Resolve(GetTenantId(request));
        return new OpenAiIntegrationStatus(
            "openai",
            resolution.Configured,
            resolution.Source,
            GetModel(configuration),
            "read_only_query_planning");
    }

    private static string GetModel(IConfiguration configuration)
    {
        return configuration["OpenAI:PlannerModel"] ?? "gpt-5.4-mini";
    }

    private static bool LooksLikeOpenAiApiKey(string? apiKey)
    {
        var trimmed = apiKey?.Trim();
        return trimmed is { Length: >= 20 } && trimmed.StartsWith("sk-", StringComparison.Ordinal);
    }

    private static string GetTenantId(HttpRequest request)
    {
        return request.Headers.TryGetValue("X-Tenant-Id", out var tenantId) && !string.IsNullOrWhiteSpace(tenantId)
            ? tenantId.ToString()
            : "local";
    }
}
