using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;
}
