using System.Text.Json.Serialization;
using PromptDbApi.Endpoints;
using PromptDbApi.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("PromptDb")
    ?? throw new InvalidOperationException("Connection string 'PromptDb' is required.");

builder.Services.AddSingleton(new DatabaseInitializer(connectionString));
builder.Services.AddSingleton(new DatasetCatalogService(connectionString));
builder.Services.AddSingleton(provider => new CsvDatasetImporter(
    connectionString,
    provider.GetRequiredService<DatasetCatalogService>()));
builder.Services.AddSingleton<IQueryPlannerService, DeterministicPlannerService>();
builder.Services.AddSingleton(new QueryExecutionService(connectionString));
builder.Services.AddSingleton(new AuditLogService(connectionString));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Text("ok"));
app.MapDatasetEndpoints();
app.MapAskEndpoints();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
