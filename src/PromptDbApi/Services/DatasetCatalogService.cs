using Dapper;
using Npgsql;
using PromptDbApi.Models;

namespace PromptDbApi.Services;

public sealed class DatasetCatalogService
{
    private readonly string _connectionString;

    public DatasetCatalogService(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<Dataset> CreateImportedDatasetAsync(
        string tenantId,
        string datasetName,
        string sourceFileName,
        string tableDisplayName,
        string tablePhysicalName,
        IReadOnlyList<InferredColumn> columns,
        CancellationToken cancellationToken)
    {
        var datasetId = NewId("ds");
        var tableId = NewId("tbl");

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await connection.ExecuteAsync(
            """
            insert into tenants (id, name)
            values (@TenantId, @TenantId)
            on conflict (id) do nothing;

            insert into datasets (id, tenant_id, name, status, source_file_name)
            values (@DatasetId, @TenantId, @DatasetName, 'imported', @SourceFileName);

            insert into dataset_tables (id, dataset_id, display_name, physical_name)
            values (@TableId, @DatasetId, @TableDisplayName, @TablePhysicalName);
            """,
            new
            {
                TenantId = tenantId,
                DatasetId = datasetId,
                DatasetName = datasetName,
                SourceFileName = sourceFileName,
                TableId = tableId,
                TableDisplayName = tableDisplayName,
                TablePhysicalName = tablePhysicalName
            },
            transaction);

        for (var index = 0; index < columns.Count; index++)
        {
            var column = columns[index];
            await connection.ExecuteAsync(
                """
                insert into dataset_columns
                    (id, table_id, display_name, physical_name, data_type, is_nullable, ordinal)
                values
                    (@Id, @TableId, @DisplayName, @PhysicalName, @DataType, @IsNullable, @Ordinal);
                """,
                new
                {
                    Id = NewId("col"),
                    TableId = tableId,
                    column.DisplayName,
                    column.PhysicalName,
                    DataType = column.Type.ToString(),
                    column.IsNullable,
                    Ordinal = index
                },
                transaction);
        }

        await transaction.CommitAsync(cancellationToken);

        return await GetDatasetAsync(tenantId, datasetId, cancellationToken)
            ?? throw new InvalidOperationException("Created dataset could not be loaded.");
    }

    public async Task<Dataset?> GetDatasetAsync(string tenantId, string datasetId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var dataset = await connection.QuerySingleOrDefaultAsync<DatasetRow>(
            """
            select id, tenant_id as TenantId, name, status, created_at as CreatedAt
            from datasets
            where tenant_id = @TenantId and id = @DatasetId;
            """,
            new { TenantId = tenantId, DatasetId = datasetId });

        if (dataset is null)
        {
            return null;
        }

        var tableRows = (await connection.QueryAsync<TableRow>(
            """
            select id, dataset_id as DatasetId, display_name as DisplayName, physical_name as PhysicalName
            from dataset_tables
            where dataset_id = @DatasetId
            order by display_name;
            """,
            new { DatasetId = datasetId })).ToArray();

        var columnRows = (await connection.QueryAsync<ColumnRow>(
            """
            select c.id,
                   c.table_id as TableId,
                   c.display_name as DisplayName,
                   c.physical_name as PhysicalName,
                   c.data_type as DataType,
                   c.is_nullable as IsNullable,
                   c.ordinal
            from dataset_columns c
            join dataset_tables t on t.id = c.table_id
            where t.dataset_id = @DatasetId
            order by c.ordinal;
            """,
            new { DatasetId = datasetId })).ToArray();

        var columnsByTable = columnRows
            .GroupBy(column => column.TableId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<DatasetColumn>)group
                    .Select(column => new DatasetColumn(
                        column.Id,
                        column.TableId,
                        column.DisplayName,
                        column.PhysicalName,
                        Enum.Parse<InferredColumnType>(column.DataType, ignoreCase: true),
                        column.IsNullable,
                        column.Ordinal))
                    .ToArray());

        var tables = tableRows
            .Select(table => new DatasetTable(
                table.Id,
                table.DatasetId,
                table.DisplayName,
                table.PhysicalName,
                columnsByTable.GetValueOrDefault(table.Id, [])))
            .ToArray();

        return new Dataset(
            dataset.Id,
            dataset.TenantId,
            dataset.Name,
            dataset.Status,
            dataset.CreatedAt,
            tables);
    }

    private static string NewId(string prefix)
    {
        return $"{prefix}_{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 1 + 20, prefix.Length + 1 + 32)];
    }

    private sealed class DatasetRow
    {
        public string Id { get; init; } = string.Empty;
        public string TenantId { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public DateTimeOffset CreatedAt { get; init; }
    }

    private sealed class TableRow
    {
        public string Id { get; init; } = string.Empty;
        public string DatasetId { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public string PhysicalName { get; init; } = string.Empty;
    }

    private sealed class ColumnRow
    {
        public string Id { get; init; } = string.Empty;
        public string TableId { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public string PhysicalName { get; init; } = string.Empty;
        public string DataType { get; init; } = string.Empty;
        public bool IsNullable { get; init; }
        public int Ordinal { get; init; }
    }
}
