using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Notifications;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class NotificationQueryService : INotificationQueryService
{
    private const int MaxItems = 15;
    private const int MaxPageSize = 100;

    private readonly IPostgresConnectionFactory _db;

    public NotificationQueryService(IPostgresConnectionFactory db) { _db = db; }

    public async Task<LoginNotificationListResponse> GetLoginNotificationsAsync(
        int limit = MaxItems,
        DateTime? since = null,
        CancellationToken cancellationToken = default)
    {
        var safeLimit = limit <= 0 ? MaxItems : Math.Min(limit, MaxItems);
        // El cliente envía el instante en ISO-8601; se normaliza a UTC para comparar contra timestamptz.
        var sinceUtc = since.HasValue ? since.Value.ToUniversalTime() : (DateTime?)null;

        using var c = _db.CreateConnection();

        var rows = await c.QueryAsync(NotificationQueries.GetLoginNotifications, new { Limit = safeLimit });
        var items = rows
            .Select(row => (LoginNotification)LoginNotificationMapper.Map(row))
            .ToList();

        var unread = await c.ExecuteScalarAsync<int>(
            NotificationQueries.CountLoginNotificationsSince, new { Since = sinceUtc });

        var total = await c.ExecuteScalarAsync<int>(NotificationQueries.CountLoginNotifications);

        return new LoginNotificationListResponse
        {
            Items = items,
            UnreadCount = Math.Max(unread, 0),
            TotalCount = total
        };
    }

    public async Task<PagedResponse<LoginNotification>> GetLoginNotificationsPageAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        using var c = _db.CreateConnection();

        var rows = await c.QueryAsync(NotificationQueries.GetLoginNotificationsPaged, new
        {
            PageSize = safePageSize,
            Offset = (safePage - 1) * safePageSize
        });

        var items = rows
            .Select(row => (LoginNotification)LoginNotificationMapper.Map(row))
            .ToList();

        var total = await c.ExecuteScalarAsync<long>(NotificationQueries.CountLoginNotifications);

        return new PagedResponse<LoginNotification>
        {
            Items = items,
            Page = safePage,
            PageSize = safePageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling((double)total / safePageSize)
        };
    }
}
