using Dapper;
using Npgsql;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class DatabaseInitializerTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=promptdbapi;Username=promptdbapi;Password=promptdbapi_dev_password";

    [Fact]
    public async Task InitializeAsyncCreatesMetadataTables()
    {
        var initializer = new DatabaseInitializer(ConnectionString);

        await initializer.InitializeAsync(CancellationToken.None);

        await using var connection = new NpgsqlConnection(ConnectionString);
        var tableNames = (await connection.QueryAsync<string>(
            """
            select table_name
            from information_schema.tables
            where table_schema = 'public'
              and table_name in ('tenants', 'datasets', 'dataset_tables', 'dataset_columns', 'import_jobs', 'prompt_logs', 'query_logs')
            order by table_name;
            """)).ToArray();

        Assert.Equal(
            ["dataset_columns", "dataset_tables", "datasets", "import_jobs", "prompt_logs", "query_logs", "tenants"],
            tableNames);
    }
}
