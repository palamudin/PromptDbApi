using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class ConfigurableQueryPlannerServiceTests
{
    [Fact]
    public async Task CreatePlanAsyncReturnsFallbackWarningWhenOpenAiPlannerFails()
    {
        var tenantId = $"tenant_{Guid.NewGuid():N}";
        var configuration = new ConfigurationBuilder().Build();
        var keyStore = new OpenAiApiKeyStore(configuration);
        keyStore.SetTenantKey(tenantId, "sk-test-abcdefghijklmnopqrstuvwxyz");
        using var httpClient = new HttpClient(new FailingHandler())
        {
            BaseAddress = new Uri("https://api.openai.com/v1/")
        };
        var openAiPlanner = new OpenAiPlannerService(
            httpClient,
            keyStore,
            configuration,
            NullLogger<OpenAiPlannerService>.Instance);
        var planner = new ConfigurableQueryPlannerService(
            keyStore,
            openAiPlanner,
            new DeterministicPlannerService(),
            NullLogger<ConfigurableQueryPlannerService>.Instance);
        var table = new DatasetTable(
            "tbl_1",
            "ds_1",
            "orders",
            "ds_abc_orders",
            [
                new DatasetColumn("col_1", "tbl_1", "Customer Name", "customer_name", InferredColumnType.Text, false, 0),
                new DatasetColumn("col_2", "tbl_1", "Amount", "amount", InferredColumnType.Decimal, false, 1)
            ]);
        var dataset = new Dataset("ds_1", tenantId, "Orders", "imported", DateTimeOffset.UtcNow, [table]);

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("Which customer spent the most?", MaxRows: 10, ReturnSql: true),
            CancellationToken.None);

        Assert.False(plan.RequiresWrite);
        Assert.Contains("\"customer_name\"", plan.Sql);
        Assert.Contains(plan.Warnings ?? [], warning => warning.Contains("OpenAI planner failed", StringComparison.Ordinal));
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("""{"error":"provider unavailable"}""")
            });
        }
    }
}
