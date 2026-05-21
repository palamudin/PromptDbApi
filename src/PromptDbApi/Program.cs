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

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

app.MapGet("/health", () => Results.Text("ok"));
app.MapGet("/", () => Results.Redirect("/health"));
app.MapDatasetEndpoints();
app.MapAskEndpoints();

app.Run();

public partial class Program;
