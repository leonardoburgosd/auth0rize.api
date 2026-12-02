using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface INotificationQueryService
{
    /// <summary>Últimos ingresos (máximo 15) para el panel de la campanita y el total sin leer.</summary>
    Task<LoginNotificationListResponse> GetLoginNotificationsAsync(
        int limit = 15,
        DateTime? since = null,
        CancellationToken cancellationToken = default);

    /// <summary>Historial completo de ingresos, paginado, para la página de Notificaciones.</summary>
    Task<PagedResponse<LoginNotification>> GetLoginNotificationsPageAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}
