using PromptDbApi.Models;

namespace PromptDbApi.Services;

public interface IQueryPlannerService
{
    Task<QueryPlan> CreatePlanAsync(Dataset dataset, AskRequest request, CancellationToken cancellationToken);
}

