using Dapper;
using Npgsql;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class QueryExecutionServiceTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=promptdbapi;Username=promptdbapi;Password=promptdbapi_dev_password";

    [Fact]
    public async Task ExecuteAsyncReturnsRowsWithMaxRowsLimit()
    {
        var tableName = $"ds_{Guid.NewGuid():N}_exec";
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.ExecuteAsync($"""
            create table "{tableName}" (name text, amount numeric);
            insert into "{tableName}" (name, amount) values ('Acme', 42), ('Beta', 10);
            """);
        var executor = new QueryExecutionService(ConnectionString);

        var rows = await executor.ExecuteAsync(
            $"""select name, amount from "{tableName}" order by amount desc""",
            maxRows: 1,
            timeout: TimeSpan.FromSeconds(5),
            CancellationToken.None);

        var row = Assert.Single(rows);
        Assert.Equal("Acme", row["name"]);
        Assert.Equal(42m, row["amount"]);
    }
}
