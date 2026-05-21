using PromptDbApi.Models;

namespace PromptDbApi.Services;

public interface ICodexIntegrationService
{
    Task<CodexIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken);

    Task<CodexLoginStartResponse> StartChatGptLoginAsync(CancellationToken cancellationToken);

    Task<CodexLoginStartResponse> StartDeviceCodeLoginAsync(CancellationToken cancellationToken);

    Task<CodexIntegrationStatus> SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken);

    Task LogoutAsync(CancellationToken cancellationToken);

    Task<CodexRateLimitStatus> GetRateLimitsAsync(CancellationToken cancellationToken);

    Task<QueryPlan> CreatePlanAsync(Dataset dataset, AskRequest request, CancellationToken cancellationToken);
}
