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
}
