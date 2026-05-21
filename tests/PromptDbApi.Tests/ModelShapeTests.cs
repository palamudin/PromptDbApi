using System.Text.Json;
using PromptDbApi.Models;

namespace PromptDbApi.Tests;

public sealed class ModelShapeTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public void AskRequestUsesStableJsonShape()
    {
        var request = new AskRequest("Which customer spent the most?", "read_only", 100, true);

        var json = JsonSerializer.Serialize(request, JsonOptions);

        Assert.Contains("\"question\":\"Which customer spent the most?\"", json);
        Assert.Contains("\"mode\":\"read_only\"", json);
        Assert.Contains("\"maxRows\":100", json);
        Assert.Contains("\"returnSql\":true", json);
    }

    [Fact]
    public void AskResponseUsesStableJsonShape()
    {
        var response = new AskResponse(
            "Acme spent the most.",
            "SELECT 1",
            [new Dictionary<string, object?> { ["customer"] = "Acme" }],
            ["limited to 100 rows"],
            "medium");

        var json = JsonSerializer.Serialize(response, JsonOptions);

        Assert.Contains("\"answer\":\"Acme spent the most.\"", json);
        Assert.Contains("\"sql\":\"SELECT 1\"", json);
        Assert.Contains("\"warnings\":[\"limited to 100 rows\"]", json);
        Assert.Contains("\"confidence\":\"medium\"", json);
    }

    [Fact]
    public void QueryPlanMarksWriteRequirements()
    {
        var plan = new QueryPlan(
            "query",
            ["orders"],
            "select",
            "SELECT * FROM orders",
            "low",
            false);

        Assert.False(plan.RequiresWrite);
    }
}
