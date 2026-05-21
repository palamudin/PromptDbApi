using PromptDbApi.Models;

namespace PromptDbApi.Services;

public sealed class ConfigurableQueryPlannerService : IQueryPlannerService
{
    private readonly OpenAiApiKeyStore _keyStore;
    private readonly OpenAiPlannerService _openAiPlannerService;
    private readonly DeterministicPlannerService _deterministicPlannerService;
    private readonly ILogger<ConfigurableQueryPlannerService> _logger;

    public ConfigurableQueryPlannerService(
        OpenAiApiKeyStore keyStore,
        OpenAiPlannerService openAiPlannerService,
        DeterministicPlannerService deterministicPlannerService,
        ILogger<ConfigurableQueryPlannerService> logger)
    {
        _keyStore = keyStore;
        _openAiPlannerService = openAiPlannerService;
        _deterministicPlannerService = deterministicPlannerService;
        _logger = logger;
    }

    public async Task<QueryPlan> CreatePlanAsync(
        Dataset dataset,
        AskRequest request,
        CancellationToken cancellationToken)
    {
        if (!_keyStore.Resolve(dataset.TenantId).Configured)
        {
            return await _deterministicPlannerService.CreatePlanAsync(dataset, request, cancellationToken);
        }

        try
        {
            return await _openAiPlannerService.CreatePlanAsync(dataset, request, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "OpenAI planner failed; falling back to deterministic planner.");
            var fallbackPlan = await _deterministicPlannerService.CreatePlanAsync(dataset, request, cancellationToken);
            var warnings = new List<string>(fallbackPlan.Warnings ?? [])
            {
                "OpenAI planner failed; local deterministic planner was used instead."
            };

            return fallbackPlan with { Warnings = warnings };
        }
    }
}
