namespace PromptDbApi.Tests;

public sealed class RelationDiscoveryFixtureTests
{
    [Fact]
    public void RelationDiscoveryFixturesContainOverlappingKeys()
    {
        var fixtureDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "fixtures",
            "relation-discovery");

        var customers = ReadHeader(Path.Combine(fixtureDirectory, "customers.csv"));
        var orders = ReadHeader(Path.Combine(fixtureDirectory, "orders.csv"));
        var shipments = ReadHeader(Path.Combine(fixtureDirectory, "shipments.csv"));
        var supportTickets = ReadHeader(Path.Combine(fixtureDirectory, "support_tickets.csv"));

        Assert.Contains("customer_id", customers);
        Assert.Contains("customer_id", orders);
        Assert.Contains("customer_id", shipments);
        Assert.Contains("customer_id", supportTickets);
        Assert.Contains("order_id", orders);
        Assert.Contains("order_id", shipments);
    }

    [Fact]
    public void SnapshotStitchingFixturesContainSurvivingAndChangedEntities()
    {
        var fixtureDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "fixtures",
            "snapshot-stitching");

        var marchCustomers = ReadRows(Path.Combine(fixtureDirectory, "customers_2025_03.csv"));
        var aprilCustomers = ReadRows(Path.Combine(fixtureDirectory, "customers_2025_04.csv"));

        Assert.Contains(marchCustomers, row => row.StartsWith("CUST-1001,", StringComparison.Ordinal));
        Assert.Contains(aprilCustomers, row => row.StartsWith("CUST-1001,", StringComparison.Ordinal));
        Assert.Contains(aprilCustomers, row => row.Contains("strategic", StringComparison.Ordinal));
        Assert.DoesNotContain(aprilCustomers, row => row.StartsWith("CUST-1004,", StringComparison.Ordinal));
        Assert.Contains(aprilCustomers, row => row.StartsWith("CUST-1005,", StringComparison.Ordinal));
    }

    private static string[] ReadHeader(string path)
    {
        var firstLine = File.ReadLines(path).First();
        return firstLine.Split(',').Select(column => column.Trim()).ToArray();
    }

    private static string[] ReadRows(string path)
    {
        return File.ReadLines(path).Skip(1).ToArray();
    }
}
