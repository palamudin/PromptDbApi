using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class DeterministicPlannerServiceTests
{
    [Fact]
    public async Task CreatePlanAsyncBuildsTopSpenderAggregationForDataset()
    {
        var table = new DatasetTable(
            "tbl_1",
            "ds_1",
            "orders",
            "ds_abc_orders",
            [
                new DatasetColumn("col_1", "tbl_1", "Customer Name", "customer_name", InferredColumnType.Text, false, 0),
                new DatasetColumn("col_2", "tbl_1", "Amount", "amount", InferredColumnType.Decimal, false, 1)
            ]);
        var dataset = new Dataset("ds_1", "local", "Orders", "imported", DateTimeOffset.UtcNow, [table]);
        var planner = new DeterministicPlannerService();

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("Which customer spent the most?", MaxRows: 10, ReturnSql: true),
            CancellationToken.None);

        Assert.False(plan.RequiresWrite);
        Assert.Equal("select", plan.Operation);
        Assert.Contains("\"customer_name\"", plan.Sql);
        Assert.Contains("sum(\"amount\")", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"ds_abc_orders\"", plan.Sql);
        Assert.Contains("limit 10", plan.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreatePlanAsyncPrefersCustomerNameOverCustomerIdForGrouping()
    {
        var table = new DatasetTable(
            "tbl_1",
            "ds_1",
            "orders",
            "ds_abc_orders",
            [
                new DatasetColumn("col_1", "tbl_1", "Customer Id", "customer_id", InferredColumnType.Text, false, 0),
                new DatasetColumn("col_2", "tbl_1", "Customer Name", "customer_name", InferredColumnType.Text, false, 1),
                new DatasetColumn("col_3", "tbl_1", "Line Revenue", "line_revenue_eur", InferredColumnType.Decimal, false, 2)
            ]);
        var dataset = new Dataset("ds_1", "local", "Orders", "imported", DateTimeOffset.UtcNow, [table]);
        var planner = new DeterministicPlannerService();

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("Which customers had the highest revenue?", MaxRows: 5, ReturnSql: true),
            CancellationToken.None);

        Assert.Contains("\"customer_name\" as label", plan.Sql);
        Assert.DoesNotContain("\"customer_id\" as label", plan.Sql);
    }

    [Fact]
    public async Task CreatePlanAsyncBuildsOldestShipmentDateQuery()
    {
        var table = new DatasetTable(
            "tbl_1",
            "ds_1",
            "warehouse",
            "ds_abc_warehouse",
            [
                new DatasetColumn("col_1", "tbl_1", "Order Date", "order_date", InferredColumnType.Timestamp, false, 0),
                new DatasetColumn("col_2", "tbl_1", "Ship Date", "ship_date", InferredColumnType.Timestamp, true, 1),
                new DatasetColumn("col_3", "tbl_1", "Customer Name", "customer_name", InferredColumnType.Text, false, 2)
            ]);
        var dataset = new Dataset("ds_1", "local", "Warehouse", "imported", DateTimeOffset.UtcNow, [table]);
        var planner = new DeterministicPlannerService();

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("What is the oldest shipment?", MaxRows: 100, ReturnSql: true),
            CancellationToken.None);

        Assert.Contains("\"ship_date\" as value", plan.Sql);
        Assert.Contains("where \"ship_date\" is not null", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("order by \"ship_date\" asc", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("limit 1", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("limit 100", plan.Sql, StringComparison.OrdinalIgnoreCase);
    }
}
