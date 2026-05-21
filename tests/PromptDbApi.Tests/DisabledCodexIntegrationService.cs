using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

internal sealed class DisabledCodexIntegrationService : ICodexIntegrationService
{
    public Task<CodexIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new CodexIntegrationStatus(
            "codex",
            true,
            false,
            "none",
            null,
            null,
            null,
            null));
    }

    public Task<CodexLoginStartResponse> StartChatGptLoginAsync(CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task<CodexLoginStartResponse> StartDeviceCodeLoginAsync(CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task<CodexIntegrationStatus> SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task LogoutAsync(CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task<CodexRateLimitStatus> GetRateLimitsAsync(CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task<QueryPlan> CreatePlanAsync(Dataset dataset, AskRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }
}
