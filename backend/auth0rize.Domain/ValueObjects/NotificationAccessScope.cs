namespace Auth0rize.Domain.ValueObjects;

/// <summary>
/// Alcance de las notificaciones que puede ver quien consulta: el superadministrador recibe todas
/// y un administrador solo las de los usuarios que pertenecen a sus dominios autorizados.
/// </summary>
public sealed class NotificationAccessScope
{
    public static NotificationAccessScope Everything { get; } = new(true, Array.Empty<long>());

    public NotificationAccessScope(bool isSuperAdmin, IReadOnlyList<long> domainIds)
    {
        IsSuperAdmin = isSuperAdmin;
        DomainIds = domainIds ?? Array.Empty<long>();
    }

    public bool IsSuperAdmin { get; }

    public IReadOnlyList<long> DomainIds { get; }

    /// <summary>Indica si el ingreso corresponde a un usuario dentro del alcance.</summary>
    public bool Allows(LoginNotification notification)
    {
        if (IsSuperAdmin) return true;
        if (DomainIds.Count == 0) return false;

        foreach (var domainId in notification.DomainIds)
        {
            if (DomainIds.Contains(domainId)) return true;
        }

        return false;
    }
}
