using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class AssignApplicationRequest
{
    [Required]
    public long UserId { get; init; }

    [Required]
    public long ApplicationId { get; init; }

    [StringLength(20)]
    public string? AccessLevel { get; init; }

    /// <summary>
    /// Rol dentro de la aplicación. Solo APPLICATION_ADMIN tiene efecto; null
    /// significa acceso de autenticación sin capacidades administrativas.
    /// </summary>
    public short? RoleId { get; init; }

    /// <summary>
    /// Atajo para otorgar el rol APPLICATION_ADMIN sin conocer su Id.
    /// Solo el superadministrador puede usarlo.
    /// </summary>
    public bool IsApplicationAdmin { get; init; }
}
