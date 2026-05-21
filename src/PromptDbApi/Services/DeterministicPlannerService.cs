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

    private static string Quote(string identifier)
    {
        return '"' + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
    }
}
