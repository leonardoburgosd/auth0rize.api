namespace Auth0rize.Infrastructure.Email;

public sealed record EmailSettings(
    string Provider,
    string Host,
    int Port,
    bool UseSsl,
    string Username,
    string Password,
    string FromAddress,
    string FromName,
    string ApiKey = "");

public sealed class EmailConfigRequest
{
    public string Provider { get; init; } = "smtp";
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 587;
    public bool UseSsl { get; init; } = true;
    public string Username { get; init; } = string.Empty;
    public string? Password { get; init; }
    public string? ApiKey { get; init; }
    public string FromAddress { get; init; } = string.Empty;
    public string FromName { get; init; } = "Auth0rize";
}

public sealed class EmailConfigResponse
{
    public string Provider { get; init; } = "smtp";
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 587;
    public bool UseSsl { get; init; } = true;
    public string Username { get; init; } = string.Empty;
    public string FromAddress { get; init; } = string.Empty;
    public string FromName { get; init; } = string.Empty;
    public bool PasswordSet { get; init; }
    public bool ApiKeySet { get; init; }
    public bool Configured { get; init; }
    public string Source { get; init; } = "none";
}

public sealed class EmailTestRequest
{
    public string To { get; init; } = string.Empty;
}

public sealed class EmailTestResponse
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
}
