using System.Globalization;
using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Endpoints;

public static class AskEndpoints
{
    public static IEndpointRouteBuilder MapAskEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/datasets/{datasetId}/ask", AskDatasetAsync);
        return endpoints;
    }

    private static async Task<IResult> AskDatasetAsync(
        string datasetId,
        AskRequest request,
        HttpRequest httpRequest,
        DatasetCatalogService catalogService,
        IQueryPlannerService plannerService,
        QueryExecutionService queryExecutionService,
        AuditLogService auditLogService,
        CancellationToken cancellationToken)
    {
        var dataset = await catalogService.GetDatasetAsync(GetTenantId(httpRequest), datasetId, cancellationToken);
        if (dataset is null)
        {
            return Results.NotFound(new { error = "Dataset not found." });
        }

        if (!request.Mode.Equals("read_only", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest(new { error = "Only read_only mode is supported." });
        }

        var tenantId = GetTenantId(httpRequest);
        var promptLogId = await auditLogService.LogPromptAsync(
            tenantId,
            dataset.Id,
            request.Question,
            cancellationToken);
        var plan = await plannerService.CreatePlanAsync(dataset, request, cancellationToken);
        if (plan.RequiresWrite)
        {
            await auditLogService.LogQueryAsync(
                tenantId,
                dataset.Id,
                promptLogId,
                plan.Sql,
                "rejected",
                "Write operations are not allowed.",
                null,
                cancellationToken);

            return Results.BadRequest(new AskResponse(
                "This question was blocked because it requires write access.",
                request.ReturnSql ? plan.Sql : null,
                [],
                ["Write operations are not allowed."],
                "high"));
        }

        var allowedTables = dataset.Tables
            .Select(table => table.PhysicalName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var validation = SqlValidationService.ValidateSelectOnly(plan.Sql, allowedTables);
        if (!validation.IsValid)
        {
            await auditLogService.LogQueryAsync(
                tenantId,
                dataset.Id,
                promptLogId,
                plan.Sql,
                "rejected",
                string.Join(" ", validation.Errors),
                null,
                cancellationToken);

            return Results.BadRequest(new AskResponse(
                "The generated query was rejected before execution.",
                request.ReturnSql ? plan.Sql : null,
                [],
                validation.Errors,
                "low"));
        }

        var maxRows = Math.Clamp(request.MaxRows, 1, 500);
        var startedAt = System.Diagnostics.Stopwatch.StartNew();
        var rows = await queryExecutionService.ExecuteAsync(
            plan.Sql,
            maxRows,
            TimeSpan.FromSeconds(10),
            cancellationToken);
        startedAt.Stop();

        await auditLogService.LogQueryAsync(
            tenantId,
            dataset.Id,
            promptLogId,
            plan.Sql,
            "accepted",
            $"Returned {rows.Count} row(s).",
            (int)startedAt.ElapsedMilliseconds,
            cancellationToken);

        return Results.Ok(new AskResponse(
            Summarize(rows),
            request.ReturnSql ? plan.Sql : null,
            rows,
            plan.Warnings ?? [],
            "medium"));
    }

    private static string Summarize(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        if (rows.Count == 0)
        {
            return "The query returned no rows.";
        }

        var first = rows[0];
        if (first.TryGetValue("label", out var label) && first.TryGetValue("total", out var total))
        {
            return $"{label} is the top result with a total of {total}.";
        }

        if (first.TryGetValue("value", out var value))
        {
            return $"The result is {FormatValue(value)}.";
        }

        return $"The query returned {rows.Count} row(s).";
    }

    private static string FormatValue(object? value)
    {
        return value switch
        {
            null => "null",
            DateTimeOffset dateTimeOffset => dateTimeOffset
                .ToUniversalTime()
                .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            DateTime dateTime => NormalizeDateTime(dateTime)
                .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }

    private static DateTime NormalizeDateTime(DateTime dateTime)
    {
        return dateTime.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
            : dateTime.ToUniversalTime();
    }

    private static string GetTenantId(HttpRequest request)
    {
        return request.Headers.TryGetValue("X-Tenant-Id", out var tenantId) && !string.IsNullOrWhiteSpace(tenantId)
            ? tenantId.ToString()
            : "local";
    }
}
