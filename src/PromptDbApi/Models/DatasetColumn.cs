using PromptDbApi.Services;

namespace PromptDbApi.Models;

public sealed record DatasetColumn(
    string Id,
    string TableId,
    string DisplayName,
    string PhysicalName,
    InferredColumnType Type,
    bool IsNullable,
    int Ordinal);

