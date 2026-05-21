namespace PromptDbApi.Models;

public sealed record Dataset(
    string Id,
    string TenantId,
    string Name,
    string Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<DatasetTable> Tables);

