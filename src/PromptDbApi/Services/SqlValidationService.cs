using System.Text.RegularExpressions;

namespace PromptDbApi.Services;

public sealed record SqlValidationResult(bool IsValid, IReadOnlyList<string> Errors);

public static partial class SqlValidationService
{
    private static readonly string[] BlockedKeywords =
    [
        "alter",
        "call",
        "copy",
        "create",
        "delete",
        "drop",
        "execute",
        "grant",
        "insert",
        "into",
        "revoke",
        "truncate",
        "update"
    ];

    public static SqlValidationResult ValidateSelectOnly(string sql, IReadOnlySet<string> allowedTables)
    {
        var errors = new List<string>();
        var trimmed = sql.Trim();

        if (trimmed.Length == 0)
        {
            errors.Add("SQL is empty.");
        }

        if (!trimmed.StartsWith("select", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Only SELECT statements are allowed.");
        }

        if (trimmed.Contains(';', StringComparison.Ordinal))
        {
            errors.Add("Multiple statements and semicolons are not allowed.");
        }

        if (trimmed.Contains("--", StringComparison.Ordinal) || trimmed.Contains("/*", StringComparison.Ordinal))
        {
            errors.Add("SQL comments are not allowed.");
        }

        foreach (var keyword in BlockedKeywords)
        {
            if (Regex.IsMatch(trimmed, $@"\b{Regex.Escape(keyword)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                errors.Add($"Blocked keyword '{keyword}' is not allowed.");
            }
        }

        var referencedTables = ExtractReferencedTables(trimmed);
        if (referencedTables.Count == 0)
        {
            errors.Add("Query must reference at least one dataset table.");
        }

        foreach (var table in referencedTables)
        {
            if (!allowedTables.Contains(table))
            {
                errors.Add($"Query references table '{table}' outside the selected dataset.");
            }
        }

        return new SqlValidationResult(errors.Count == 0, errors);
    }

    private static IReadOnlySet<string> ExtractReferencedTables(string sql)
    {
        return TableReferenceRegex()
            .Matches(sql)
            .Select(match => match.Groups["quoted"].Success
                ? match.Groups["quoted"].Value
                : match.Groups["bare"].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    [GeneratedRegex("""\b(?:from|join)\s+(?:"(?<quoted>[^"]+)"|(?<bare>[a-zA-Z_][a-zA-Z0-9_\.]*))""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TableReferenceRegex();
}
