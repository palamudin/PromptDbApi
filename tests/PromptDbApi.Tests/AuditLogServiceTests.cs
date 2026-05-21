using Dapper;
using Npgsql;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class AuditLogServiceTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=promptdbapi;Username=promptdbapi;Password=promptdbapi_dev_password";

    [Fact]
    public async Task LogPromptAndQueryAsyncPersistAuditRows()
    {
        await new DatabaseInitializer(ConnectionString).InitializeAsync(CancellationToken.None);
        var catalog = new DatasetCatalogService(ConnectionString);
        var dataset = await catalog.CreateImportedDatasetAsync(
            $"tenant_{Guid.NewGuid():N}",
            "Audit Dataset",
            "audit.csv",
            "audit",
            $"ds_{Guid.NewGuid():N}_audit",
            [new InferredColumn("Name", "name", InferredColumnType.Text, false)],
            CancellationToken.None);
        var audit = new AuditLogService(ConnectionString);

        var promptLogId = await audit.LogPromptAsync(
            dataset.TenantId,
            dataset.Id,
            "Show names",
            CancellationToken.None);
        await audit.LogQueryAsync(
            dataset.TenantId,
            dataset.Id,
            promptLogId,
            "select * from \"ds_audit\"",
            "accepted",
            "ok",
            12,
            CancellationToken.None);

        await using var connection = new NpgsqlConnection(ConnectionString);
        var promptCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from prompt_logs where id = @PromptLogId",
            new { PromptLogId = promptLogId });
        var queryCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from query_logs where prompt_log_id = @PromptLogId and status = 'accepted'",
            new { PromptLogId = promptLogId });

        Assert.Equal(1, promptCount);
        Assert.Equal(1, queryCount);
    }
}
