namespace Auth0rize.Infrastructure.AI;

public sealed record AiSettings(
    string Provider,
    string BaseUrl,
    string ApiKey,
    string Model,
    bool IsEnabled);

public sealed class AiConfigRequest
{
    public string Provider { get; init; } = "groq";
    public string BaseUrl { get; init; } = string.Empty;
    public string? ApiKey { get; init; }
    public string Model { get; init; } = string.Empty;
    public bool IsEnabled { get; init; } = true;
}

public sealed class AiConfigResponse
{
    public string Provider { get; init; } = "groq";
    public string BaseUrl { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public bool ApiKeySet { get; init; }
    public bool Configured { get; init; }
    public string Source { get; init; } = "none";
}

public sealed class AiTestRequest
{
    public string Prompt { get; init; } = "ping";
}

public sealed class AiModelsRequest
{
    public string? Provider { get; init; }
    public string? BaseUrl { get; init; }
    public string? ApiKey { get; init; }
}

public sealed class AiModelInfo
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool Free { get; init; }
    public long? ContextLength { get; init; }
}

public sealed class AiModelsResponse
{
    public string Provider { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = string.Empty;
    public IReadOnlyList<AiModelInfo> Models { get; init; } = [];
}

public sealed class AiTestResponse
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public string? Reply { get; init; }
}
