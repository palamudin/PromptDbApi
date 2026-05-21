using PromptDbApi.Models;

namespace PromptDbApi.Services;

public sealed class DeterministicPlannerService : IQueryPlannerService
{
    private static readonly string[] WriteWords = ["insert", "update", "delete", "drop", "alter", "truncate", "create"];

    public Task<QueryPlan> CreatePlanAsync(Dataset dataset, AskRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (WriteWords.Any(word => request.Question.Contains(word, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(new QueryPlan(
                "blocked",
                [],
                "write",
                string.Empty,
                "high",
                true));
        }

        var table = dataset.Tables.FirstOrDefault()
            ?? throw new InvalidOperationException("Dataset has no tables.");

        var maxRows = Math.Clamp(request.MaxRows, 1, 500);
        var groupColumn = FindTextGroupColumn(table);
        var numericColumn = FindNumericColumn(table);
        var temporalDirection = FindTemporalSortDirection(request.Question);
        var timestampColumn = temporalDirection is null ? null : FindTimestampColumn(table, request.Question);

        if (temporalDirection is not null && timestampColumn is not null)
        {
            var direction = temporalDirection == TemporalSortDirection.Ascending ? "asc" : "desc";
            var sql =
                $"""
                select {Quote(timestampColumn.PhysicalName)} as value
                from {Quote(table.PhysicalName)}
                where {Quote(timestampColumn.PhysicalName)} is not null
                order by {Quote(timestampColumn.PhysicalName)} {direction}
                limit 1
                """.ReplaceLineEndings(" ");

            return Task.FromResult(new QueryPlan(
                "query",
                [table.PhysicalName],
                "select",
                sql,
                "low",
                false));
        }

        if (groupColumn is not null && numericColumn is not null && LooksLikeTopAggregation(request.Question))
        {
            var sql =
                $"""
                select {Quote(groupColumn.PhysicalName)} as label,
                       sum({Quote(numericColumn.PhysicalName)}) as total
                from {Quote(table.PhysicalName)}
                group by {Quote(groupColumn.PhysicalName)}
                order by total desc
                limit {maxRows}
                """.ReplaceLineEndings(" ");

            return Task.FromResult(new QueryPlan(
                "query",
                [table.PhysicalName],
                "select",
                sql,
                "low",
                false));
        }

        return Task.FromResult(new QueryPlan(
            "query",
            [table.PhysicalName],
            "select",
            $"select * from {Quote(table.PhysicalName)} limit {maxRows}",
            "medium",
            false));
    }

    private static DatasetColumn? FindTextGroupColumn(DatasetTable table)
    {
        return table.Columns.FirstOrDefault(column =>
                column.Type == InferredColumnType.Text &&
                column.PhysicalName.Contains("customer", StringComparison.OrdinalIgnoreCase) &&
                column.PhysicalName.Contains("name", StringComparison.OrdinalIgnoreCase))
            ?? table.Columns.FirstOrDefault(column =>
                column.Type == InferredColumnType.Text &&
                column.PhysicalName.Contains("name", StringComparison.OrdinalIgnoreCase))
            ?? table.Columns.FirstOrDefault(column =>
                column.Type == InferredColumnType.Text &&
                column.PhysicalName.Contains("customer", StringComparison.OrdinalIgnoreCase))
            ?? table.Columns.FirstOrDefault(column => column.Type == InferredColumnType.Text);
    }

    private static DatasetColumn? FindTimestampColumn(DatasetTable table, string question)
    {
        return table.Columns
            .Where(column => column.Type == InferredColumnType.Timestamp)
            .Select(column => new
            {
                Column = column,
                Score = ScoreTimestampColumn(column.PhysicalName, question)
            })
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Column.Ordinal)
            .Select(candidate => candidate.Column)
            .FirstOrDefault();
    }

    private static int ScoreTimestampColumn(string physicalName, string question)
    {
        var score = 0;

        if (ContainsAny(question, "shipment", "shipping", "shipped", "ship"))
        {
            if (physicalName.Equals("ship_date", StringComparison.OrdinalIgnoreCase) ||
                physicalName.EndsWith("_ship_date", StringComparison.OrdinalIgnoreCase))
            {
                score += 120;
            }
            else if (physicalName.Contains("ship", StringComparison.OrdinalIgnoreCase))
            {
                score += 80;
            }
        }

        if (ContainsAny(question, "delivery", "delivered") &&
            physicalName.Contains("deliver", StringComparison.OrdinalIgnoreCase))
        {
            score += 100;
        }

        if (ContainsAny(question, "order", "ordered") &&
            physicalName.Contains("order", StringComparison.OrdinalIgnoreCase))
        {
            score += 100;
        }

        if (ContainsAny(question, "expiry", "expire", "expiration") &&
            physicalName.Contains("expir", StringComparison.OrdinalIgnoreCase))
        {
            score += 100;
        }

        if (ContainsAny(question, "created", "creation", "import") &&
            physicalName.Contains("created", StringComparison.OrdinalIgnoreCase))
        {
            score += 100;
        }

        if (physicalName.Contains("date", StringComparison.OrdinalIgnoreCase) ||
            physicalName.Contains("time", StringComparison.OrdinalIgnoreCase))
        {
            score += 1;
        }

        return score;
    }

    private static DatasetColumn? FindNumericColumn(DatasetTable table)
    {
        return table.Columns.FirstOrDefault(column =>
                IsNumeric(column) &&
                (column.PhysicalName.Contains("amount", StringComparison.OrdinalIgnoreCase) ||
                 column.PhysicalName.Contains("total", StringComparison.OrdinalIgnoreCase) ||
                 column.PhysicalName.Contains("spend", StringComparison.OrdinalIgnoreCase) ||
                 column.PhysicalName.Contains("revenue", StringComparison.OrdinalIgnoreCase)))
            ?? table.Columns.FirstOrDefault(IsNumeric);
    }

    private static bool IsNumeric(DatasetColumn column)
    {
        return column.Type is InferredColumnType.Decimal or InferredColumnType.Integer;
    }

    private static bool LooksLikeTopAggregation(string question)
    {
        return question.Contains("most", StringComparison.OrdinalIgnoreCase) ||
               question.Contains("top", StringComparison.OrdinalIgnoreCase) ||
               question.Contains("highest", StringComparison.OrdinalIgnoreCase);
    }

    private static TemporalSortDirection? FindTemporalSortDirection(string question)
    {
        if (ContainsAny(question, "oldest", "earliest", "first"))
        {
            return TemporalSortDirection.Ascending;
        }

        if (ContainsAny(question, "latest", "newest", "recent", "last"))
        {
            return TemporalSortDirection.Descending;
        }

        return null;
    }

    private static bool ContainsAny(string value, params string[] words)
    {
        return words.Any(word => value.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private static string Quote(string identifier)
    {
        return '"' + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
    }

    private enum TemporalSortDirection
    {
        Ascending,
        Descending
    }
}
