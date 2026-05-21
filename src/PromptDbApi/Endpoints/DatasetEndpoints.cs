using CsvHelper;
using PromptDbApi.Services;

namespace PromptDbApi.Endpoints;

public static class DatasetEndpoints
{
    public static IEndpointRouteBuilder MapDatasetEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/datasets");

        group.MapGet("/{datasetId}", GetDatasetAsync);
        group.MapGet("/{datasetId}/tables/{tableId}/rows", PreviewRowsAsync);
        group.MapPost("/upload", UploadDatasetAsync);

        return endpoints;
    }

    private static async Task<IResult> PreviewRowsAsync(
        string datasetId,
        string tableId,
        int? limit,
        HttpRequest request,
        DatasetCatalogService catalogService,
        QueryExecutionService queryExecutionService,
        CancellationToken cancellationToken)
    {
        var dataset = await catalogService.GetDatasetAsync(GetTenantId(request), datasetId, cancellationToken);
        if (dataset is null)
        {
            return Results.NotFound(new { error = "Dataset not found." });
        }

        var table = dataset.Tables.FirstOrDefault(candidate => candidate.Id == tableId);
        if (table is null)
        {
            return Results.NotFound(new { error = "Table not found." });
        }

        var maxRows = Math.Clamp(limit ?? 50, 1, 200);
        var rows = await queryExecutionService.ExecuteAsync(
            $"select * from {QuoteIdentifier(table.PhysicalName)}",
            maxRows,
            TimeSpan.FromSeconds(10),
            cancellationToken);

        return Results.Ok(new
        {
            datasetId = dataset.Id,
            tableId = table.Id,
            columns = table.Columns,
            rows
        });
    }

    private static async Task<IResult> GetDatasetAsync(
        string datasetId,
        HttpRequest request,
        DatasetCatalogService catalogService,
        CancellationToken cancellationToken)
    {
        var dataset = await catalogService.GetDatasetAsync(GetTenantId(request), datasetId, cancellationToken);
        return dataset is null ? Results.NotFound(new { error = "Dataset not found." }) : Results.Ok(dataset);
    }

    private static async Task<IResult> UploadDatasetAsync(
        HttpRequest request,
        CsvDatasetImporter importer,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            return Results.BadRequest(new { error = "Upload must use multipart form data." });
        }

        var form = await request.ReadFormAsync(cancellationToken);
        var file = form.Files.GetFile("file");
        if (file is null || file.Length == 0)
        {
            return Results.BadRequest(new { error = "Upload requires a non-empty file field named 'file'." });
        }

        if (!Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest(new { error = "Only CSV uploads are supported in this build." });
        }

        var datasetName = form.TryGetValue("datasetName", out var providedName) && !string.IsNullOrWhiteSpace(providedName)
            ? providedName.ToString()
            : Path.GetFileNameWithoutExtension(file.FileName);

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await importer.ImportAsync(
                GetTenantId(request),
                datasetName,
                file.FileName,
                stream,
                cancellationToken);

            return Results.Ok(new
            {
                datasetId = result.Dataset.Id,
                status = result.Dataset.Status,
                tables = result.Dataset.Tables.Select(table => table.DisplayName).ToArray()
            });
        }
        catch (Exception exception) when (IsClientImportFailure(exception))
        {
            return Results.BadRequest(new
            {
                error = "CSV import failed.",
                detail = exception.Message
            });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var logger = loggerFactory.CreateLogger("PromptDbApi.Endpoints.DatasetEndpoints");
            logger.LogError(exception, "Dataset upload failed for {FileName}.", file.FileName);

            return Results.Problem(
                title: "Dataset upload failed.",
                detail: "The file could not be imported. Check server logs for the underlying exception.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private static bool IsClientImportFailure(Exception exception)
    {
        return exception is CsvHelperException or InvalidOperationException or FormatException;
    }

    private static string GetTenantId(HttpRequest request)
    {
        return request.Headers.TryGetValue("X-Tenant-Id", out var tenantId) && !string.IsNullOrWhiteSpace(tenantId)
            ? tenantId.ToString()
            : "local";
    }

    private static string QuoteIdentifier(string identifier)
    {
        return '"' + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
    }
}
