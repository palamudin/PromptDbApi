using System.Text;
using Dapper;
using Npgsql;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class CsvDatasetImporterTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=promptdbapi;Username=promptdbapi;Password=promptdbapi_dev_password";

    [Fact]
    public async Task ImportAsyncCreatesPhysicalTableAndCatalogEntry()
    {
        await new DatabaseInitializer(ConnectionString).InitializeAsync(CancellationToken.None);
        var importer = new CsvDatasetImporter(ConnectionString, new DatasetCatalogService(ConnectionString));
        var tenantId = $"tenant_{Guid.NewGuid():N}";
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(
            """
            Customer Name,Amount,Paid
            Acme,42.50,true
            Beta,10,false
            """));

        var result = await importer.ImportAsync(
            tenantId,
            "May Orders",
            "orders.csv",
            stream,
            CancellationToken.None);

        Assert.Equal(2, result.RowCount);
        Assert.Equal("May Orders", result.Dataset.Name);
        var table = Assert.Single(result.Dataset.Tables);
        Assert.StartsWith("ds_", table.PhysicalName);
        Assert.Equal(["customer_name", "amount", "paid"], table.Columns.Select(column => column.PhysicalName));

        await using var connection = new NpgsqlConnection(ConnectionString);
        var rowCount = await connection.ExecuteScalarAsync<int>(
            $"""select count(*) from "{table.PhysicalName}";""");

        Assert.Equal(2, rowCount);
    }

    [Fact]
    public async Task ImportAsyncStoresTimestampColumnsWithoutLocalOffsetFailures()
    {
        await new DatabaseInitializer(ConnectionString).InitializeAsync(CancellationToken.None);
        var importer = new CsvDatasetImporter(ConnectionString, new DatasetCatalogService(ConnectionString));
        var tenantId = $"tenant_{Guid.NewGuid():N}";
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(
            """
            Received At,Amount
            2026-04-29,42.50
            2026-05-01T10:30:00+02:00,10
            """));

        var result = await importer.ImportAsync(
            tenantId,
            "Warehouse Dates",
            "warehouse.csv",
            stream,
            CancellationToken.None);

        var table = Assert.Single(result.Dataset.Tables);
        Assert.Equal(InferredColumnType.Timestamp, table.Columns[0].Type);

        await using var connection = new NpgsqlConnection(ConnectionString);
        var rowCount = await connection.ExecuteScalarAsync<int>(
            $"""select count(*) from "{table.PhysicalName}";""");

        Assert.Equal(2, rowCount);
    }
}
