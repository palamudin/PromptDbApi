namespace PromptDbApi.Models;

public sealed record QueryPlan(
    string Intent,
    IReadOnlyList<string> Tables,
    string Operation,
    string Sql,
    string Risk,
    bool RequiresWrite,
    IReadOnlyList<string>? Warnings = null);
