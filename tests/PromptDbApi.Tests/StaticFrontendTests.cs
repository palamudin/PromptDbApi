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

    [Fact]
    public void DatasetsPageSupportsTimelineOrderingMetadata()
    {
        var appSource = File.ReadAllText(ProjectPath("src", "PromptDbApi", "ClientApp", "src", "App.tsx"));
        var datasetPanelSource = File.ReadAllText(ProjectPath(
            "src",
            "PromptDbApi",
            "ClientApp",
            "src",
            "components",
            "DatasetPanel.tsx"));

        Assert.Contains("workspaceDatasets", appSource);
        Assert.Contains("sequenceIndex", appSource);
        Assert.Contains("Sort by date", datasetPanelSource);
        Assert.Contains("Snapshot label", datasetPanelSource);
        Assert.Contains("Snapshot date", datasetPanelSource);
        Assert.Contains("Move earlier", datasetPanelSource);
        Assert.Contains("Move later", datasetPanelSource);
    }

    [Fact]
    public void DatasetsPageSupportsUnloadingWorkspaceDatasets()
    {
        var appSource = File.ReadAllText(ProjectPath("src", "PromptDbApi", "ClientApp", "src", "App.tsx"));
        var datasetPanelSource = File.ReadAllText(ProjectPath(
            "src",
            "PromptDbApi",
            "ClientApp",
            "src",
            "components",
            "DatasetPanel.tsx"));

        Assert.Contains("handleRemoveDataset", appSource);
        Assert.Contains("onRemoveDataset={handleRemoveDataset}", appSource);
        Assert.Contains("normalizeWorkspaceSequence(items.filter", appSource);
        Assert.Contains("Remove dataset", datasetPanelSource);
        Assert.Contains("onRemoveDataset(item.dataset.id)", datasetPanelSource);
    }

    private static string ProjectPath(params string[] parts)
    {
        return Path.Combine(
            [
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "..",
                .. parts
            ]);
    }
}
