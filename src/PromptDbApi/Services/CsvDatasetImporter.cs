using System.Globalization;
using System.Text;
using CsvHelper;
using Dapper;
using Npgsql;
using PromptDbApi.Models;

namespace PromptDbApi.Services;

public sealed record ImportDatasetResult(Dataset Dataset, int RowCount);

public sealed class CsvDatasetImporter
{
    private readonly string _connectionString;
    private readonly DatasetCatalogService _catalogService;

    public CsvDatasetImporter(string connectionString, DatasetCatalogService catalogService)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
        _catalogService = catalogService;
    }

    public async Task<ImportDatasetResult> ImportAsync(
        string tenantId,
        string datasetName,
        string sourceFileName,
        Stream stream,
        CancellationToken cancellationToken)
    {
        var parsed = ParseCsv(stream);
        if (parsed.Headers.Count == 0)
        {
            throw new InvalidOperationException("CSV file must contain a header row.");
        }

        var columns = SchemaInferenceService.InferColumns(parsed.Headers, parsed.Rows);
        var tableDisplayName = IdentifierNormalizer.NormalizeIdentifier(
            Path.GetFileNameWithoutExtension(sourceFileName),
            "table");
        var tablePhysicalName = $"ds_{Guid.NewGuid():N}"[..15] + $"_{tableDisplayName}";

        await CreateAndLoadPhysicalTableAsync(tablePhysicalName, columns, parsed.Rows, cancellationToken);

        var dataset = await _catalogService.CreateImportedDatasetAsync(
            tenantId,
            datasetName,
            sourceFileName,
            tableDisplayName,
            tablePhysicalName,
            columns,
            cancellationToken);

        return new ImportDatasetResult(dataset, parsed.Rows.Count);
    }

    private async Task CreateAndLoadPhysicalTableAsync(
        string tablePhysicalName,
        IReadOnlyList<InferredColumn> columns,
        IReadOnlyList<IReadOnlyList<string?>> rows,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var createSql = BuildCreateTableSql(tablePhysicalName, columns);
        await connection.ExecuteAsync(createSql);

        if (rows.Count == 0)
        {
            return;
        }

        var columnList = string.Join(", ", columns.Select(column => QuoteIdentifier(column.PhysicalName)));
        var parameterList = string.Join(", ", columns.Select((_, index) => $"@p{index}"));
        var insertSql = $"insert into {QuoteIdentifier(tablePhysicalName)} ({columnList}) values ({parameterList});";

        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var parameters = new DynamicParameters();
            for (var index = 0; index < columns.Count; index++)
            {
                var rawValue = index < row.Count ? row[index] : null;
                parameters.Add($"p{index}", ConvertValue(rawValue, columns[index].Type));
            }

            await connection.ExecuteAsync(insertSql, parameters);
        }
    }

    private static CsvParseResult ParseCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        if (!csv.Read() || !csv.ReadHeader())
        {
            throw new InvalidOperationException("CSV file must contain a header row.");
        }

        var headers = csv.HeaderRecord?.ToArray() ?? [];
        var rows = new List<IReadOnlyList<string?>>();

        while (csv.Read())
        {
            rows.Add(headers.Select(header => csv.GetField(header)).ToArray());
        }

        return new CsvParseResult(headers, rows);
    }

    private static string BuildCreateTableSql(string tablePhysicalName, IReadOnlyList<InferredColumn> columns)
    {
        var columnSql = columns
            .Select(column => $"{QuoteIdentifier(column.PhysicalName)} {ToPostgresType(column.Type)}")
            .ToArray();

        return $"create table {QuoteIdentifier(tablePhysicalName)} ({string.Join(", ", columnSql)});";
    }

    private static object? ConvertValue(string? value, InferredColumnType type)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return type switch
        {
            InferredColumnType.Boolean => bool.Parse(trimmed),
            InferredColumnType.Decimal => decimal.Parse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture),
            InferredColumnType.Integer => long.Parse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture),
            InferredColumnType.Timestamp => DateTimeOffset.Parse(
                trimmed,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
            _ => trimmed
        };
    }

    private static string ToPostgresType(InferredColumnType type)
    {
        return type switch
        {
            InferredColumnType.Boolean => "boolean",
            InferredColumnType.Decimal => "numeric",
            InferredColumnType.Integer => "bigint",
            InferredColumnType.Timestamp => "timestamptz",
            _ => "text"
        };
    }

    private static string QuoteIdentifier(string identifier)
    {
        return '"' + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
    }

    private sealed record CsvParseResult(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string?>> Rows);
}
