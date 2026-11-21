using System.Text.Json.Serialization;

namespace Auth0rize.Application.DTOs.Responses;

public sealed class UserInfoResponse
{
    [JsonPropertyName("sub")]
    public long UserId { get; init; }

    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    [JsonPropertyName("preferred_username")]
    public string? UserName { get; init; }

    [JsonPropertyName("given_name")]
    public string? FirstName { get; init; }

    [JsonPropertyName("family_name")]
    public string? LastName { get; init; }

    [JsonPropertyName("email_verified")]
    public bool EmailVerified { get; init; }
}
