using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class SchemaInferenceServiceTests
{
    [Fact]
    public void InferColumnsDetectsCommonTypesAndNullability()
    {
        var headers = new[] { "Id", "Amount", "Paid", "Created", "Notes" };
        var rows = new[]
        {
            new string?[] { "1", "12.50", "true", "2026-05-21", "first" },
            new string?[] { "2", "9.99", "false", "", "second" }
        };

        var columns = SchemaInferenceService.InferColumns(headers, rows);

        Assert.Collection(
            columns,
            column =>
            {
                Assert.Equal("Id", column.DisplayName);
                Assert.Equal("id", column.PhysicalName);
                Assert.Equal(InferredColumnType.Integer, column.Type);
                Assert.False(column.IsNullable);
            },
            column =>
            {
                Assert.Equal(InferredColumnType.Decimal, column.Type);
                Assert.Equal("amount", column.PhysicalName);
            },
            column =>
            {
                Assert.Equal(InferredColumnType.Boolean, column.Type);
                Assert.Equal("paid", column.PhysicalName);
            },
            column =>
            {
                Assert.Equal(InferredColumnType.Timestamp, column.Type);
                Assert.Equal("created", column.PhysicalName);
                Assert.True(column.IsNullable);
            },
            column =>
            {
                Assert.Equal(InferredColumnType.Text, column.Type);
                Assert.Equal("notes", column.PhysicalName);
            });
    }

    [Fact]
    public void InferColumnsTreatsMixedValuesAsText()
    {
        var headers = new[] { "Reference" };
        var rows = new[]
        {
            new string?[] { "123" },
            new string?[] { "A-123" }
        };

        var columns = SchemaInferenceService.InferColumns(headers, rows);

        Assert.Equal(InferredColumnType.Text, columns.Single().Type);
    }

    [Theory]
    [InlineData("customer_phone", "+38665000218", "+38665000219")]
    [InlineData("postal_code", "01234", "90210")]
    [InlineData("sku", "10001", "10002")]
    public void InferColumnsPreservesFormattedIdentifierColumnsAsText(string header, string firstValue, string secondValue)
    {
        var headers = new[] { header };
        var rows = new[]
        {
            new string?[] { firstValue },
            new string?[] { secondValue }
        };

        var columns = SchemaInferenceService.InferColumns(headers, rows);

        Assert.Equal(InferredColumnType.Text, columns.Single().Type);
    }
}
