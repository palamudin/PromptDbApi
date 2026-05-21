using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class AskEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=promptdbapi;Username=promptdbapi;Password=promptdbapi_dev_password";

    private readonly WebApplicationFactory<Program> _factory;

    public AskEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AskEndpointReturnsRowsSummaryAndSqlForImportedCsv()
    {
        using var client = CreateClientWithDisabledCodex();
        var datasetId = await UploadOrdersCsvAsync(client);

        using var askResponse = await client.PostAsJsonAsync(
            $"/api/datasets/{datasetId}/ask",
            new AskRequest("Which customer spent the most?", MaxRows: 5, ReturnSql: true));
        var json = await JsonDocument.ParseAsync(await askResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, askResponse.StatusCode);
        Assert.Contains("Acme", json.RootElement.GetProperty("answer").GetString());
        Assert.Contains("select", json.RootElement.GetProperty("sql").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Acme", json.RootElement.GetProperty("rows")[0].GetProperty("label").GetString());
        Assert.Equal("medium", json.RootElement.GetProperty("confidence").GetString());

        await using var connection = new NpgsqlConnection(ConnectionString);
        var promptCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from prompt_logs where dataset_id = @DatasetId",
            new { DatasetId = datasetId });
        var acceptedQueryCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from query_logs where dataset_id = @DatasetId and status = 'accepted'",
            new { DatasetId = datasetId });

        Assert.Equal(1, promptCount);
        Assert.Equal(1, acceptedQueryCount);
    }

    [Fact]
    public async Task AskEndpointRejectsWriteIntent()
    {
        using var client = CreateClientWithDisabledCodex();
        var datasetId = await UploadOrdersCsvAsync(client);

        using var askResponse = await client.PostAsJsonAsync(
            $"/api/datasets/{datasetId}/ask",
            new AskRequest("Delete all rows", MaxRows: 5, ReturnSql: true));

        Assert.Equal(HttpStatusCode.BadRequest, askResponse.StatusCode);

        await using var connection = new NpgsqlConnection(ConnectionString);
        var rejectedQueryCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from query_logs where dataset_id = @DatasetId and status = 'rejected'",
            new { DatasetId = datasetId });

        Assert.Equal(1, rejectedQueryCount);
    }

    [Fact]
    public async Task AskEndpointReturnsSingleOldestShipmentValue()
    {
        using var client = CreateClientWithDisabledCodex();
        var datasetId = await UploadShipmentCsvAsync(client);

        using var askResponse = await client.PostAsJsonAsync(
            $"/api/datasets/{datasetId}/ask",
            new AskRequest("What is the oldest shipment?", MaxRows: 100, ReturnSql: true));
        var json = await JsonDocument.ParseAsync(await askResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, askResponse.StatusCode);
        Assert.Contains("\"ship_date\" as value", json.RootElement.GetProperty("sql").GetString());
        Assert.Contains("order by \"ship_date\" asc", json.RootElement.GetProperty("sql").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Single(json.RootElement.GetProperty("rows").EnumerateArray());
        Assert.Equal("2025-01-15T00:00:00Z", json.RootElement.GetProperty("rows")[0].GetProperty("value").GetString());
        Assert.Contains("2025-01-15", json.RootElement.GetProperty("answer").GetString());
    }

    private static async Task<string> UploadOrdersCsvAsync(HttpClient client)
    {
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(
            """
            Customer Name,Amount
            Acme,42.50
            Beta,10
            """));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(fileContent, "file", "orders.csv");
        form.Add(new StringContent("Orders"), "datasetName");

        using var uploadResponse = await client.PostAsync("/api/datasets/upload", form);
        var uploadJson = await JsonDocument.ParseAsync(await uploadResponse.Content.ReadAsStreamAsync());

        return uploadJson.RootElement.GetProperty("datasetId").GetString()
            ?? throw new InvalidOperationException("Upload response did not include a dataset ID.");
    }

    private static async Task<string> UploadShipmentCsvAsync(HttpClient client)
    {
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(
            """
            Order Date,Ship Date,Customer Name
            2025-03-01,2025-03-05,Acme
            2025-01-10,2025-01-15,Beta
            2025-02-12,,Gamma
            """));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(fileContent, "file", "shipments.csv");
        form.Add(new StringContent("Shipments"), "datasetName");

        using var uploadResponse = await client.PostAsync("/api/datasets/upload", form);
        var uploadJson = await JsonDocument.ParseAsync(await uploadResponse.Content.ReadAsStreamAsync());

        return uploadJson.RootElement.GetProperty("datasetId").GetString()
            ?? throw new InvalidOperationException("Upload response did not include a dataset ID.");
    }

    private HttpClient CreateClientWithDisabledCodex()
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICodexIntegrationService>();
                services.AddSingleton<ICodexIntegrationService, DisabledCodexIntegrationService>();
            });
        }).CreateClient();
    }
}
