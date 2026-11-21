using System.Text.Json.Serialization;

namespace Auth0rize.Application.DTOs.Responses;

public sealed class AuthorizeCodeResponse
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("redirect_uri")]
    public string RedirectUri { get; init; } = string.Empty;
}
