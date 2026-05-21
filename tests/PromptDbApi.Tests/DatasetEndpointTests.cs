using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PromptDbApi.Tests;

public sealed class DatasetEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public DatasetEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UploadCsvReturnsDatasetAndDetailEndpointShowsSchema()
    {
        using var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(
            """
            Customer Name,Amount
            Acme,42.50
            """));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(fileContent, "file", "orders.csv");
        form.Add(new StringContent("May Orders"), "datasetName");

        using var uploadResponse = await client.PostAsync("/api/datasets/upload", form);
        var uploadJson = await JsonDocument.ParseAsync(await uploadResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var datasetId = uploadJson.RootElement.GetProperty("datasetId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(datasetId));
        Assert.Equal("imported", uploadJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("orders", uploadJson.RootElement.GetProperty("tables")[0].GetString());

        using var detailResponse = await client.GetAsync($"/api/datasets/{datasetId}");
        var detailJson = await JsonDocument.ParseAsync(await detailResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.Equal("May Orders", detailJson.RootElement.GetProperty("name").GetString());
        Assert.Equal("customer_name", detailJson.RootElement.GetProperty("tables")[0].GetProperty("columns")[0].GetProperty("physicalName").GetString());
        Assert.Equal("Text", detailJson.RootElement.GetProperty("tables")[0].GetProperty("columns")[0].GetProperty("type").GetString());
    }

    [Fact]
    public async Task UploadInvalidCsvReturnsJsonError()
    {
        using var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("\n"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(fileContent, "file", "empty-header.csv");

        using var uploadResponse = await client.PostAsync("/api/datasets/upload", form);
        var uploadJson = await JsonDocument.ParseAsync(await uploadResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.BadRequest, uploadResponse.StatusCode);
        Assert.Contains("CSV", uploadJson.RootElement.GetProperty("error").GetString());
    }
}
