using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PromptDbApi.Models;
using PromptDbApi.Services;

namespace PromptDbApi.Tests;

public sealed class OpenAiPlannerServiceTests
{
    [Fact]
    public async Task CreatePlanAsyncPostsSchemaContextAndParsesStructuredPlan()
    {
        var tenantId = $"tenant_{Guid.NewGuid():N}";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OpenAI:PlannerModel"] = "gpt-test-mini"
            })
            .Build();
        var keyStore = new OpenAiApiKeyStore(configuration);
        keyStore.SetTenantKey(tenantId, "sk-test-abcdefghijklmnopqrstuvwxyz");
        using var handler = new CapturingHandler(
            """
            {
              "output": [
                {
                  "type": "message",
                  "content": [
                    {
                      "type": "output_text",
                      "text": "{\"intent\":\"query\",\"tables\":[\"ds_abc_orders\"],\"operation\":\"select\",\"sql\":\"select \\\"customer_name\\\" from \\\"ds_abc_orders\\\" limit 10\",\"risk\":\"low\",\"requiresWrite\":false}"
                    }
                  ]
                }
              ]
            }
            """);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.openai.com/v1/")
        };
        var planner = new OpenAiPlannerService(
            httpClient,
            keyStore,
            configuration,
            NullLogger<OpenAiPlannerService>.Instance);
        var table = new DatasetTable(
            "tbl_1",
            "ds_1",
            "orders",
            "ds_abc_orders",
            [
                new DatasetColumn("col_1", "tbl_1", "Customer Name", "customer_name", InferredColumnType.Text, false, 0)
            ]);
        var dataset = new Dataset("ds_1", tenantId, "Orders", "imported", DateTimeOffset.UtcNow, [table]);

        var plan = await planner.CreatePlanAsync(
            dataset,
            new AskRequest("Show customers", MaxRows: 10, ReturnSql: true),
            CancellationToken.None);

        Assert.Equal("query", plan.Intent);
        Assert.Equal("select", plan.Operation);
        Assert.Contains("\"ds_abc_orders\"", plan.Sql);
        Assert.False(plan.RequiresWrite);
        Assert.NotNull(handler.Request);
        Assert.Equal(HttpMethod.Post, handler.Request.Method);
        Assert.Equal("https://api.openai.com/v1/responses", handler.Request.RequestUri?.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization?.Scheme);
        Assert.Equal("sk-test-abcdefghijklmnopqrstuvwxyz", handler.Request.Headers.Authorization?.Parameter);
        Assert.NotNull(handler.RequestBody);
        Assert.Contains("gpt-test-mini", handler.RequestBody);
        Assert.Contains("json_schema", handler.RequestBody);
        Assert.Contains("ds_abc_orders", handler.RequestBody);
        Assert.DoesNotContain("sk-test", handler.RequestBody);
    }

    private sealed class CapturingHandler : HttpMessageHandler, IDisposable
    {
        private readonly string _responseBody;

        public CapturingHandler(string responseBody)
        {
            _responseBody = responseBody;
        }

        public HttpRequestMessage? Request { get; private set; }

        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responseBody)
            };
        }
    }
}
