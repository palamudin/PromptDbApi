namespace PromptDbApi.Models;

public sealed record AuditLog(
    string Id,
    string TenantId,
    string DatasetId,
    string Action,
    string Message,
    DateTimeOffset CreatedAt);

