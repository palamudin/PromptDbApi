using System.Collections.Concurrent;

namespace PromptDbApi.Services;

public sealed class OpenAiApiKeyStore
{
    private readonly ConcurrentDictionary<string, string> _tenantKeys = new(StringComparer.Ordinal);
    private readonly IConfiguration _configuration;

    public OpenAiApiKeyStore(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public OpenAiApiKeyResolution Resolve(string tenantId)
    {
        if (_tenantKeys.TryGetValue(tenantId, out var tenantKey))
        {
            return new OpenAiApiKeyResolution(true, "tenant", tenantKey);
        }

        var configuredKey = _configuration["OpenAI:ApiKey"] ?? _configuration["OPENAI_API_KEY"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            return new OpenAiApiKeyResolution(true, "environment", configuredKey);
        }

        return new OpenAiApiKeyResolution(false, "none", null);
    }

    public void SetTenantKey(string tenantId, string apiKey)
    {
        _tenantKeys[tenantId] = apiKey;
    }

    public void ClearTenantKey(string tenantId)
    {
        _tenantKeys.TryRemove(tenantId, out _);
    }
}

public sealed record OpenAiApiKeyResolution(bool Configured, string Source, string? ApiKey);
