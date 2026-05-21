namespace PromptDbApi.Models;

public sealed record AskResponse(
    string Answer,
    string? Sql,
    IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows,
    IReadOnlyList<string> Warnings,
    string Confidence);

