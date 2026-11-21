using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed record UpdateCompanyUserRequest
{
    [Required]
    public long UserId { get; init; }

    [Required]
    public long CompanyId { get; init; }

    public short? RoleId { get; init; }

    [StringLength(20)]
    public string? AccessLevel { get; init; }
}
