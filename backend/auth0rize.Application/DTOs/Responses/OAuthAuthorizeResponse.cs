namespace Auth0rize.Application.DTOs.Responses;

public sealed class OAuthAuthorizeResponse
{
    public string Code { get; init; } = string.Empty;
    public string? State { get; init; }
    public DateTime ExpirationDate { get; init; }
}
