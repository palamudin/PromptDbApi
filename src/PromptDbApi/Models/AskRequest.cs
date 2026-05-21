namespace PromptDbApi.Models;

public sealed record AskRequest(
    string Question,
    string Mode = "read_only",
    int MaxRows = 100,
    bool ReturnSql = false);

