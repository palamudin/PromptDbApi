using Dapper;
using Npgsql;

namespace PromptDbApi.Services;

public sealed class QueryExecutionService
{
    private readonly string _connectionString;

    public QueryExecutionService(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ExecuteAsync(
        string sql,
        int maxRows,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        if (maxRows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRows), "Max rows must be greater than zero.");
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            $"select * from ({sql}) as promptdb_result limit @MaxRows;",
            new { MaxRows = maxRows },
            commandTimeout: Math.Max(1, (int)Math.Ceiling(timeout.TotalSeconds)),
            cancellationToken: cancellationToken);

        var rows = await connection.QueryAsync(command);

        return rows
            .Select(row => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>(
                (IDictionary<string, object?>)row,
                StringComparer.OrdinalIgnoreCase))
            .ToArray();
    }
}
