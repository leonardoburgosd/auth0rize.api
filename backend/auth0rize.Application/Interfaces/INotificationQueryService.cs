using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface INotificationQueryService
{
    Task<LoginNotificationListResponse> GetLoginNotificationsAsync(
        int limit = 15,
        DateTime? since = null,
        CancellationToken cancellationToken = default);
}
