using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class SetupVerifyLinkRequest
{
    [Required]
    public string Token { get; init; } = string.Empty;
}
