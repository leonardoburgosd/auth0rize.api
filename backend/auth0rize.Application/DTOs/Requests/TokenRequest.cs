using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class TokenRequest
{
    [Required]
    [JsonPropertyName("grant_type")]
    public string GrantType { get; init; } = string.Empty;

    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("redirect_uri")]
    public string? RedirectUri { get; init; }

    [Required]
    [JsonPropertyName("client_id")]
    public string ClientId { get; init; } = string.Empty;

    [JsonPropertyName("client_secret")]
    public string? ClientSecret { get; init; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("code_verifier")]
    public string? CodeVerifier { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }
}
