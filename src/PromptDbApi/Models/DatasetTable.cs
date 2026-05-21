namespace PromptDbApi.Models;

public sealed record DatasetTable(
    string Id,
    string DatasetId,
    string DisplayName,
    string PhysicalName,
    IReadOnlyList<DatasetColumn> Columns);

