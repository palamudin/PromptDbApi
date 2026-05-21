using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class DatasetCatalogServiceTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=promptdbapi;Username=promptdbapi;Password=promptdbapi_dev_password";

    [Fact]
    public async Task CreateImportedDatasetAsyncPersistsAndLoadsDatasetCatalog()
    {
        await new DatabaseInitializer(ConnectionString).InitializeAsync(CancellationToken.None);
        var catalog = new DatasetCatalogService(ConnectionString);
        var tenantId = $"tenant_{Guid.NewGuid():N}";
        var columns = new[]
        {
            new InferredColumn("Customer Name", "customer_name", InferredColumnType.Text, false),
            new InferredColumn("Amount", "amount", InferredColumnType.Decimal, true)
        };

        var created = await catalog.CreateImportedDatasetAsync(
            tenantId,
            "Orders May",
            "orders.csv",
            "orders",
            $"ds_{Guid.NewGuid():N}_orders",
            columns,
            CancellationToken.None);

        var loaded = await catalog.GetDatasetAsync(tenantId, created.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(created.Id, loaded.Id);
        Assert.Equal("Orders May", loaded.Name);
        Assert.Equal("imported", loaded.Status);
        var table = Assert.Single(loaded.Tables);
        Assert.Equal("orders", table.DisplayName);
        Assert.Equal(2, table.Columns.Count);
        Assert.Equal("customer_name", table.Columns[0].PhysicalName);
        Assert.Equal(InferredColumnType.Decimal, table.Columns[1].Type);
    }
}
