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

    public async Task<NotificationAccessScope> ResolveScopeAsync(
        long userId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        if (isSuperAdmin) return NotificationAccessScope.Everything;

        using var c = _db.CreateConnection();
        var domainIds = (await c.QueryAsync<long>(NotificationQueries.GetUserDomainIds, new { UserId = userId })).ToList();

        return new NotificationAccessScope(false, domainIds);
    }

    public async Task<LoginNotificationListResponse> GetLoginNotificationsAsync(
        NotificationAccessScope scope,
        int limit = MaxItems,
        DateTime? since = null,
        CancellationToken cancellationToken = default)
    {
        var safeLimit = limit <= 0 ? MaxItems : Math.Min(limit, MaxItems);
        // El cliente envía el instante en ISO-8601; se normaliza a UTC para comparar contra timestamptz.
        var sinceUtc = since.HasValue ? since.Value.ToUniversalTime() : (DateTime?)null;

        if (!scope.IsSuperAdmin && scope.DomainIds.Count == 0)
        {
            return new LoginNotificationListResponse { Items = Array.Empty<LoginNotification>(), UnreadCount = 0, TotalCount = 0 };
        }

        var filters = BuildScopeFilters(scope);

        using var c = _db.CreateConnection();

        var rows = await c.QueryAsync(NotificationQueries.GetLoginNotifications, new
        {
            filters.AllDomains,
            filters.DomainIds,
            Limit = safeLimit
        });
        var items = rows
            .Select(row => (LoginNotification)LoginNotificationMapper.Map(row))
            .ToList();

        var unread = await c.ExecuteScalarAsync<int>(
            NotificationQueries.CountLoginNotificationsSince, new
            {
                filters.AllDomains,
                filters.DomainIds,
                Since = sinceUtc
            });

        var total = await c.ExecuteScalarAsync<int>(NotificationQueries.CountLoginNotifications, new
        {
            filters.AllDomains,
            filters.DomainIds
        });

        return new LoginNotificationListResponse
        {
            Items = items,
            UnreadCount = Math.Max(unread, 0),
            TotalCount = total
        };
    }

    public async Task<PagedResponse<LoginNotification>> GetLoginNotificationsPageAsync(
        NotificationAccessScope scope,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        if (!scope.IsSuperAdmin && scope.DomainIds.Count == 0)
        {
            return new PagedResponse<LoginNotification>
            {
                Items = Array.Empty<LoginNotification>(),
                Page = safePage,
                PageSize = safePageSize,
                TotalItems = 0,
                TotalPages = 0
            };
        }

        var filters = BuildScopeFilters(scope);

        using var c = _db.CreateConnection();

        var rows = await c.QueryAsync(NotificationQueries.GetLoginNotificationsPaged, new
        {
            filters.AllDomains,
            filters.DomainIds,
            PageSize = safePageSize,
            Offset = (safePage - 1) * safePageSize
        });

        var items = rows
            .Select(row => (LoginNotification)LoginNotificationMapper.Map(row))
            .ToList();

        var total = await c.ExecuteScalarAsync<long>(NotificationQueries.CountLoginNotifications, new
        {
            filters.AllDomains,
            filters.DomainIds
        });

        return new PagedResponse<LoginNotification>
        {
            Items = items,
            Page = safePage,
            PageSize = safePageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling((double)total / safePageSize)
        };
    }

    private static (bool AllDomains, long[] DomainIds) BuildScopeFilters(NotificationAccessScope scope) =>
        (scope.IsSuperAdmin, scope.IsSuperAdmin ? Array.Empty<long>() : scope.DomainIds.ToArray());
}
