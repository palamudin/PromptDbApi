using System.Globalization;

namespace PromptDbApi.Services;

public enum InferredColumnType
{
    Text,
    Integer,
    Decimal,
    Boolean,
    Timestamp
}

public sealed record InferredColumn(
    string DisplayName,
    string PhysicalName,
    InferredColumnType Type,
    bool IsNullable);

public static class SchemaInferenceService
{
    public static IReadOnlyList<InferredColumn> InferColumns(
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string?>> sampleRows)
    {
        var physicalNames = IdentifierNormalizer.NormalizeIdentifiers(headers, "column");
        var columns = new List<InferredColumn>();

        for (var columnIndex = 0; columnIndex < headers.Count; columnIndex++)
        {
            var values = sampleRows
                .Select(row => columnIndex < row.Count ? row[columnIndex] : null)
                .ToArray();

            columns.Add(new InferredColumn(
                headers[columnIndex],
                physicalNames[columnIndex],
                InferType(values),
                values.Any(IsBlank)));
        }

        return columns;
    }

    private static InferredColumnType InferType(IEnumerable<string?> values)
    {
        var nonBlankValues = values
            .Where(value => !IsBlank(value))
            .Select(value => value!.Trim())
            .ToArray();

        if (nonBlankValues.Length == 0)
        {
            return InferredColumnType.Text;
        }

        if (nonBlankValues.All(value => bool.TryParse(value, out _)))
        {
            return InferredColumnType.Boolean;
        }

        if (nonBlankValues.All(value => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
        {
            return InferredColumnType.Integer;
        }

        if (nonBlankValues.All(value => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _)))
        {
            return InferredColumnType.Decimal;
        }

        if (nonBlankValues.All(value => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _)))
        {
            return InferredColumnType.Timestamp;
        }

        return InferredColumnType.Text;
    }

    private static bool IsBlank(string? value)
    {
        return string.IsNullOrWhiteSpace(value);
    }
}
