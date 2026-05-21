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

            var physicalName = physicalNames[columnIndex];
            var inferredType = ShouldPreserveFormatting(physicalName)
                ? InferredColumnType.Text
                : InferType(values);

            columns.Add(new InferredColumn(
                headers[columnIndex],
                physicalName,
                inferredType,
                values.Any(IsBlank)));
        }

        return columns;
    }

    private static bool ShouldPreserveFormatting(string physicalName)
    {
        return physicalName.Contains("phone", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("mobile", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("fax", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("postal", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("postcode", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("zip", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("barcode", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Equals("sku", StringComparison.OrdinalIgnoreCase) ||
            physicalName.EndsWith("_sku", StringComparison.OrdinalIgnoreCase) ||
            physicalName.EndsWith("_code", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Equals("code", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Equals("ean", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Equals("upc", StringComparison.OrdinalIgnoreCase);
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

        if (nonBlankValues.All(value => DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out _)))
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
