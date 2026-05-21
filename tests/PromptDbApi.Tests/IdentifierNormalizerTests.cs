using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class IdentifierNormalizerTests
{
    [Fact]
    public void NormalizeIdentifierCreatesSafeLowercaseNames()
    {
        var result = IdentifierNormalizer.NormalizeIdentifier(" Customer Name (£) ");

        Assert.Equal("customer_name", result);
    }

    [Fact]
    public void NormalizeIdentifierFallsBackWhenInputHasNoUsableCharacters()
    {
        var result = IdentifierNormalizer.NormalizeIdentifier("!!!", "column");

        Assert.Equal("column", result);
    }

    [Fact]
    public void NormalizeIdentifiersDeduplicatesNamesWithStableSuffixes()
    {
        var result = IdentifierNormalizer.NormalizeIdentifiers(["Amount", "amount", "amount!!"]);

        Assert.Equal(["amount", "amount_2", "amount_3"], result);
    }

    [Fact]
    public void NormalizeIdentifierPrefixesNamesThatStartWithDigits()
    {
        var result = IdentifierNormalizer.NormalizeIdentifier("2026 Revenue", "column");

        Assert.Equal("column_2026_revenue", result);
    }
}
