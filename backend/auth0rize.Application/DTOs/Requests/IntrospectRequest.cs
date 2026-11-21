using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class IntrospectRequest
{
    [Required]
    [JsonPropertyName("token")]
    public string Token { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("client_id")]
    public string ClientId { get; init; } = string.Empty;

    [JsonPropertyName("client_secret")]
    public string? ClientSecret { get; init; }

    [JsonPropertyName("token_type_hint")]
    public string? TokenTypeHint { get; init; }
}
