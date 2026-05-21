using System.Text;

namespace PromptDbApi.Services;

public static class IdentifierNormalizer
{
    public static string NormalizeIdentifier(string? value, string fallbackPrefix = "field")
    {
        var normalized = new StringBuilder();
        var previousWasUnderscore = false;

        foreach (var character in value?.Trim().ToLowerInvariant() ?? string.Empty)
        {
            if (character is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                normalized.Append(character);
                previousWasUnderscore = false;
                continue;
            }

            if (!previousWasUnderscore && normalized.Length > 0)
            {
                normalized.Append('_');
                previousWasUnderscore = true;
            }
        }

        var identifier = normalized.ToString().Trim('_');
        if (identifier.Length == 0)
        {
            identifier = fallbackPrefix;
        }

        if (identifier[0] is >= '0' and <= '9')
        {
            identifier = $"{fallbackPrefix}_{identifier}";
        }

        return identifier;
    }

    public static IReadOnlyList<string> NormalizeIdentifiers(IEnumerable<string?> values, string fallbackPrefix = "field")
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var identifiers = new List<string>();

        foreach (var value in values)
        {
            var identifier = NormalizeIdentifier(value, fallbackPrefix);
            counts.TryGetValue(identifier, out var seenCount);
            seenCount++;
            counts[identifier] = seenCount;

            identifiers.Add(seenCount == 1 ? identifier : $"{identifier}_{seenCount}");
        }

        return identifiers;
    }
}
