using PromptDbApi.Models;

namespace PromptDbApi.Services;

public sealed class ConfigurableQueryPlannerService : IQueryPlannerService
{
    private readonly ICodexIntegrationService _codexIntegrationService;
    private readonly OpenAiApiKeyStore _keyStore;
    private readonly OpenAiPlannerService _openAiPlannerService;
    private readonly DeterministicPlannerService _deterministicPlannerService;
    private readonly ILogger<ConfigurableQueryPlannerService> _logger;

    public ConfigurableQueryPlannerService(
        ICodexIntegrationService codexIntegrationService,
        OpenAiApiKeyStore keyStore,
        OpenAiPlannerService openAiPlannerService,
        DeterministicPlannerService deterministicPlannerService,
        ILogger<ConfigurableQueryPlannerService> logger)
    {
        _codexIntegrationService = codexIntegrationService;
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
        var codexStatus = await _codexIntegrationService.GetStatusAsync(cancellationToken);
        if (codexStatus.Configured)
        {
            try
            {
                return await _codexIntegrationService.CreatePlanAsync(dataset, request, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Codex planner failed; trying the next configured planner.");
                return await CreateOpenAiOrDeterministicPlanAsync(
                    dataset,
                    request,
                    "Codex planner failed; the next configured planner was used instead.",
                    cancellationToken);
            }
        }

        return await CreateOpenAiOrDeterministicPlanAsync(dataset, request, null, cancellationToken);
    }

    private async Task<QueryPlan> CreateOpenAiOrDeterministicPlanAsync(
        Dataset dataset,
        AskRequest request,
        string? priorWarning,
        CancellationToken cancellationToken)
    {
        if (!_keyStore.Resolve(dataset.TenantId).Configured)
        {
            var deterministicPlan = await _deterministicPlannerService.CreatePlanAsync(dataset, request, cancellationToken);
            return AddWarning(deterministicPlan, priorWarning);
        }

        try
        {
            var openAiPlan = await _openAiPlannerService.CreatePlanAsync(dataset, request, cancellationToken);
            return AddWarning(openAiPlan, priorWarning);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "OpenAI planner failed; falling back to deterministic planner.");
            var fallbackPlan = await _deterministicPlannerService.CreatePlanAsync(dataset, request, cancellationToken);
            var warnings = new List<string>(fallbackPlan.Warnings ?? [])
            {
                "OpenAI planner failed; local deterministic planner was used instead."
            };
            if (!string.IsNullOrWhiteSpace(priorWarning))
            {
                warnings.Insert(0, priorWarning);
            }

            return fallbackPlan with { Warnings = warnings };
        }
    }

    private static QueryPlan AddWarning(QueryPlan plan, string? warning)
    {
        if (string.IsNullOrWhiteSpace(warning))
        {
            return plan;
        }

        var warnings = new List<string>(plan.Warnings ?? [])
        {
            warning
        };
        return plan with { Warnings = warnings };
    }
}
