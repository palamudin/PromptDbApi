using Dapper;
using Npgsql;

namespace PromptDbApi.Services;

public sealed class AuditLogService
{
    private readonly string _connectionString;

    public AuditLogService(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<string> LogPromptAsync(
        string tenantId,
        string datasetId,
        string question,
        CancellationToken cancellationToken)
    {
        var id = NewId("prompt");
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            insert into prompt_logs (id, tenant_id, dataset_id, question)
            values (@Id, @TenantId, @DatasetId, @Question);
            """,
            new { Id = id, TenantId = tenantId, DatasetId = datasetId, Question = question });

        return id;
    }

    public async Task LogQueryAsync(
        string tenantId,
        string datasetId,
        string? promptLogId,
        string? sql,
        string status,
        string message,
        int? durationMs,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            insert into query_logs (id, tenant_id, dataset_id, prompt_log_id, sql, status, message, duration_ms)
            values (@Id, @TenantId, @DatasetId, @PromptLogId, @Sql, @Status, @Message, @DurationMs);
            """,
            new
            {
                Id = NewId("query"),
                TenantId = tenantId,
                DatasetId = datasetId,
                PromptLogId = promptLogId,
                Sql = sql,
                Status = status,
                Message = message,
                DurationMs = durationMs
            });
    }

    private static string NewId(string prefix)
    {
        return $"{prefix}_{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 1 + 20, prefix.Length + 1 + 32)];
    }
}
