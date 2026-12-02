using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface INotificationQueryService
{
    /// <summary>Resuelve qué ingresos puede ver el solicitante (todo o solo sus dominios).</summary>
    Task<NotificationAccessScope> ResolveScopeAsync(
        long userId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    /// <summary>Últimos ingresos (máximo 15) para el panel de la campanita y el total sin leer.</summary>
    Task<LoginNotificationListResponse> GetLoginNotificationsAsync(
        NotificationAccessScope scope,
        int limit = 15,
        DateTime? since = null,
        CancellationToken cancellationToken = default);

    /// <summary>Historial completo de ingresos, paginado, para la página de Notificaciones.</summary>
    Task<PagedResponse<LoginNotification>> GetLoginNotificationsPageAsync(
        NotificationAccessScope scope,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}
