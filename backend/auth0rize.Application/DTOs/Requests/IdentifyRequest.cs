using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed record IdentifyRequest
{
    [Required]
    public string EmailOrUserName { get; init; } = string.Empty;
}
