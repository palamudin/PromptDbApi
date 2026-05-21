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

    private static string[] ReadHeader(string path)
    {
        var firstLine = File.ReadLines(path).First();
        return firstLine.Split(',').Select(column => column.Trim()).ToArray();
    }
}
