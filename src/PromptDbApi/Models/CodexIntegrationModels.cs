using System.Text.Json;

namespace PromptDbApi.Models;

public sealed record CodexIntegrationStatus(
    string Provider,
    bool Available,
    bool Configured,
    string Source,
    string? AuthMode,
    string? Email,
    string? PlanType,
    string? Error);

public sealed record CodexLoginStartResponse(
    string Type,
    string? LoginId,
    string? AuthUrl,
    string? VerificationUrl,
    string? UserCode);

public sealed record SaveCodexApiKeyRequest(string ApiKey);

public sealed record CodexRateLimitStatus(
    string Provider,
    JsonElement? RateLimits);
