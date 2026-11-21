using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class CreateRedirectUriRequest
{
    [Required]
    public long ApplicationId { get; init; }

    [Required]
    [Url]
    [StringLength(2048)]
    public string RedirectUri { get; init; } = string.Empty;
}
