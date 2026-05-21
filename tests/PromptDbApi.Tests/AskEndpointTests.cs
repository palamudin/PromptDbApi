using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using PromptDbApi.Models;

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
        using var client = _factory.CreateClient();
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
        using var client = _factory.CreateClient();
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
}
