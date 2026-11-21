using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class ConfirmEmailRequest
{
    [Required]
    public string Token { get; init; } = string.Empty;

    [Required]
    public long UserId { get; init; }
}
