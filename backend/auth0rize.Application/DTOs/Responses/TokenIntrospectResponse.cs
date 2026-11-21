namespace Auth0rize.Application.DTOs.Responses;

public sealed class TokenIntrospectResponse
{
    public bool Active { get; init; }
    public string? Sub { get; init; }
    public string? ClientId { get; init; }
    public string? Scope { get; init; }
    public long? Exp { get; init; }
    public long? Iat { get; init; }
    public string? Iss { get; init; }
    public string? TokenType { get; init; }
}
