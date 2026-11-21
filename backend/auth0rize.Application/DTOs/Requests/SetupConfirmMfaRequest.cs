using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class SetupConfirmMfaRequest
{
    [Required]
    public string MfaSetupToken { get; init; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string Code { get; init; } = string.Empty;
}
