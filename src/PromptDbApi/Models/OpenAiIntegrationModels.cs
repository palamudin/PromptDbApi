namespace PromptDbApi.Models;

public sealed record SaveOpenAiApiKeyRequest(string ApiKey);

public sealed record OpenAiIntegrationStatus(
    string Provider,
    bool Configured,
    string Source,
    string Model,
    string Authority);
