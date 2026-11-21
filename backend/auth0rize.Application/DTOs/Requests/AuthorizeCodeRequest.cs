using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class AuthorizeCodeRequest
{
    [JsonPropertyName("response_type")]
    public string? ResponseType { get; init; }

    [Required]
    [JsonPropertyName("client_id")]
    public string ClientId { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("redirect_uri")]
    public string RedirectUri { get; init; } = string.Empty;

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("code_challenge")]
    public string? CodeChallenge { get; init; }

    [JsonPropertyName("code_challenge_method")]
    public string? CodeChallengeMethod { get; init; }
}
