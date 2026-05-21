using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PromptDbApi.Tests;

public sealed class StaticFrontendTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public StaticFrontendTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RootServesFrontendShell()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("PromptDbApi", body);
        Assert.Contains("""<div id="root"></div>""", body);
    }

    [Fact]
    public void SidebarUsesDatasetsAsMergedUploadAndSchemaView()
    {
        var sidebarSource = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "src",
            "PromptDbApi",
            "ClientApp",
            "src",
            "components",
            "Sidebar.tsx"));
        var appSource = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "src",
            "PromptDbApi",
            "ClientApp",
            "src",
            "App.tsx"));

        Assert.Contains("label: 'Datasets'", sidebarSource);
        Assert.DoesNotContain("label: 'Upload'", sidebarSource);
        Assert.DoesNotContain("label: 'Schema'", sidebarSource);
        Assert.DoesNotContain("UploadPanel", appSource);
    }
}
