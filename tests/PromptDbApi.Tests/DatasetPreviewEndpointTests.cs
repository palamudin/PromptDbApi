using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PromptDbApi.Tests;

public sealed class DatasetPreviewEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public DatasetPreviewEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PreviewRowsEndpointReturnsImportedRowsForDatasetTable()
    {
        using var client = _factory.CreateClient();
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
        var datasetId = uploadJson.RootElement.GetProperty("datasetId").GetString();

        using var detailResponse = await client.GetAsync($"/api/datasets/{datasetId}");
        var detailJson = await JsonDocument.ParseAsync(await detailResponse.Content.ReadAsStreamAsync());
        var tableId = detailJson.RootElement.GetProperty("tables")[0].GetProperty("id").GetString();

        using var previewResponse = await client.GetAsync($"/api/datasets/{datasetId}/tables/{tableId}/rows?limit=10");
        var previewJson = await JsonDocument.ParseAsync(await previewResponse.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        Assert.Equal(2, previewJson.RootElement.GetProperty("rows").GetArrayLength());
        Assert.Equal("Acme", previewJson.RootElement.GetProperty("rows")[0].GetProperty("customer_name").GetString());
        Assert.Equal(42.50m, previewJson.RootElement.GetProperty("rows")[0].GetProperty("amount").GetDecimal());
    }
}
