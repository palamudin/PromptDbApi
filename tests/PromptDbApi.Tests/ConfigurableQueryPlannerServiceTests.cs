using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class ConfigurableQueryPlannerServiceTests
{
    [Fact]
    public async Task CreatePlanAsyncPrefersCodexWhenCodexAccountIsConfigured()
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
        var codexPlanner = new FakeCodexIntegrationService(
            new CodexIntegrationStatus(
                "codex",
                true,
                true,
                "chatgpt",
                "chatgpt",
                "user@example.com",
                "plus",
                null),
            new QueryPlan(
                "query",
                ["ds_abc_orders"],
                "select",
                """SELECT "customer_name" FROM "ds_abc_orders" LIMIT 10""",
                "low",
                false));
        var planner = new ConfigurableQueryPlannerService(
            codexPlanner,
            keyStore,
            openAiPlanner,
            new DeterministicPlannerService(),
            NullLogger<ConfigurableQueryPlannerService>.Instance);
        var dataset = BuildOrdersDataset(tenantId);

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("Show customers", MaxRows: 10, ReturnSql: true),
            CancellationToken.None);

        Assert.Equal("""SELECT "customer_name" FROM "ds_abc_orders" LIMIT 10""", plan.Sql);
        Assert.Equal(1, codexPlanner.PlanCalls);
    }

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
            new FakeCodexIntegrationService(
                new CodexIntegrationStatus("codex", true, false, "none", null, null, null, null),
                null),
            keyStore,
            openAiPlanner,
            new DeterministicPlannerService(),
            NullLogger<ConfigurableQueryPlannerService>.Instance);
        var dataset = BuildOrdersDataset(tenantId);

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("Which customer spent the most?", MaxRows: 10, ReturnSql: true),
            CancellationToken.None);

        Assert.False(plan.RequiresWrite);
        Assert.Contains("\"customer_name\"", plan.Sql);
        Assert.Contains(plan.Warnings ?? [], warning => warning.Contains("OpenAI planner failed", StringComparison.Ordinal));
    }

    private static Dataset BuildOrdersDataset(string tenantId)
    {
        var table = new DatasetTable(
            "tbl_1",
            "ds_1",
            "orders",
            "ds_abc_orders",
            [
                new DatasetColumn("col_1", "tbl_1", "Customer Name", "customer_name", InferredColumnType.Text, false, 0),
                new DatasetColumn("col_2", "tbl_1", "Amount", "amount", InferredColumnType.Decimal, false, 1)
            ]);

        return new Dataset("ds_1", tenantId, "Orders", "imported", DateTimeOffset.UtcNow, [table]);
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

    private sealed class FakeCodexIntegrationService : ICodexIntegrationService
    {
        private readonly CodexIntegrationStatus _status;
        private readonly QueryPlan? _plan;

        public FakeCodexIntegrationService(CodexIntegrationStatus status, QueryPlan? plan)
        {
            _status = status;
            _plan = plan;
        }

        public int PlanCalls { get; private set; }

        public Task<CodexIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(_status);
        }

        public Task<CodexLoginStartResponse> StartChatGptLoginAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<CodexLoginStartResponse> StartDeviceCodeLoginAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<CodexIntegrationStatus> SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task LogoutAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<CodexRateLimitStatus> GetRateLimitsAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<QueryPlan> CreatePlanAsync(Dataset dataset, AskRequest request, CancellationToken cancellationToken)
        {
            PlanCalls++;
            return Task.FromResult(_plan ?? throw new InvalidOperationException("No fake Codex plan configured."));
        }
    }
}
