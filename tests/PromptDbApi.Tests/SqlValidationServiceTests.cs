using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class SqlValidationServiceTests
{
    [Fact]
    public void ValidateAllowsSingleSelectAgainstAllowedTable()
    {
        var result = SqlValidationService.ValidateSelectOnly(
            """select customer_name from "ds_abc_orders" limit 10""",
            new HashSet<string>(["ds_abc_orders"]));

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("delete from \"ds_abc_orders\"")]
    [InlineData("select * from \"ds_abc_orders\"; drop table tenants")]
    [InlineData("select * from \"ds_abc_orders\" -- leak")]
    [InlineData("/* leak */ select * from \"ds_abc_orders\"")]
    public void ValidateRejectsDangerousSql(string sql)
    {
        var result = SqlValidationService.ValidateSelectOnly(sql, new HashSet<string>(["ds_abc_orders"]));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidateRejectsTablesOutsideDatasetAllowlist()
    {
        var result = SqlValidationService.ValidateSelectOnly(
            """select * from tenants""",
            new HashSet<string>(["ds_abc_orders"]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("outside", StringComparison.OrdinalIgnoreCase));
    }
}
