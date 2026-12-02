using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Mapping;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class AuditQueryService : IAuditQueryService
{
    private readonly IPostgresConnectionFactory _db;

    public AuditQueryService(IPostgresConnectionFactory db) { _db = db; }

    public async Task<PagedResponse<AuditEventResponse>> GetAuthenticationEventsAsync(
        long? userId = null,
        long? applicationId = null,
        long? domainId = null,
        string? source = null,
        string? eventType = null,
        bool? success = null,
        string? search = null,
        bool onlySessions = false,
        DateTime? startDate = null,
        DateTime? endDate = null,
        PaginationParams? pagination = null,
        CancellationToken ct = default)
    {
        var p = pagination ?? new PaginationParams();
        var off = (p.Page - 1) * p.PageSize;
        var normalizedSource = string.IsNullOrWhiteSpace(source) ? null : source.Trim().ToUpperInvariant();
        var normalizedEventType = string.IsNullOrWhiteSpace(eventType) ? null : eventType.Trim().ToUpperInvariant();
        var searchPattern = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

        var filters = new
        {
            UserId = userId,
            ApplicationId = applicationId,
            DomainId = domainId,
            Source = normalizedSource,
            EventType = normalizedEventType,
            Success = success,
            SearchPattern = searchPattern,
            OnlySessions = onlySessions,
            StartDate = startDate,
            EndDate = endDate
        };

        using var c = _db.CreateConnection();
        var items = (await c.QueryAsync(AuditQueries.GetAuthenticationEvents, new
        {
            filters.UserId,
            filters.ApplicationId,
            filters.DomainId,
            filters.Source,
            filters.EventType,
            filters.Success,
            filters.SearchPattern,
            filters.OnlySessions,
            filters.StartDate,
            filters.EndDate,
            p.PageSize,
            Offset = off
        })).ToList();

        var total = await c.ExecuteScalarAsync<long>(AuditQueries.CountAuthenticationEvents, filters);

        return new PagedResponse<AuditEventResponse>
        {
            Items = items.Select(i => (AuditEventResponse)EntityMapper.MapAuditEvent(i)).ToList(),
            Page = p.Page,
            PageSize = p.PageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling((double)total / p.PageSize)
        };
    }

    public async Task<AuditEventResponse?> GetAuthenticationEventAsync(
        long id,
        CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var row = await c.QuerySingleOrDefaultAsync(AuditQueries.GetAuthenticationEventById, new { Id = id });
        return row is null ? null : EntityMapper.MapAuditEvent(row);
    }

    public async Task<PagedResponse<AdministrativeEventResponse>> GetAdministrativeEventsAsync(
        long? userId = null,
        long? targetUserId = null,
        long? domainId = null,
        long? companyId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        PaginationParams? pagination = null,
        CancellationToken ct = default)
    {
        var p = pagination ?? new PaginationParams();
        var off = (p.Page - 1) * p.PageSize;

        using var c = _db.CreateConnection();
        var items = (await c.QueryAsync(AuditQueries.GetAdministrativeEvents, new
        {
            UserId = userId,
            TargetUserId = targetUserId,
            DomainId = domainId,
            CompanyId = companyId,
            StartDate = startDate,
            EndDate = endDate,
            p.PageSize,
            Offset = off
        })).ToList();

        var total = await c.ExecuteScalarAsync<long>(AuditQueries.CountAdministrativeEvents, new
        {
            UserId = userId,
            TargetUserId = targetUserId,
            DomainId = domainId,
            CompanyId = companyId,
            StartDate = startDate,
            EndDate = endDate
        });

        return new PagedResponse<AdministrativeEventResponse>
        {
            Items = items.Select(i => (AdministrativeEventResponse)EntityMapper.MapAdministrativeEvent(i)).ToList(),
            Page = p.Page,
            PageSize = p.PageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling((double)total / p.PageSize)
        };
    }

    public async Task<DashboardActivityStatsResponse> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection();

        var sessionsByDay = (await c.QueryAsync<ChartPointRow>(AuditQueries.GetSessionsByDay)).ToList();
        var sessionsByMonth = (await c.QueryAsync<ChartPointRow>(AuditQueries.GetSessionsByMonth)).ToList();
        var usersByMonth = (await c.QueryAsync<ChartPointRow>(AuditQueries.GetUsersByMonth)).ToList();

        return new DashboardActivityStatsResponse
        {
            SessionsByDay = sessionsByDay.Select(ToResponse).ToList(),
            SessionsByMonth = sessionsByMonth.Select(ToResponse).ToList(),
            UsersByMonth = usersByMonth.Select(ToResponse).ToList()
        };
    }

    private static DashboardChartPointResponse ToResponse(ChartPointRow row) => new()
    {
        Date = row.Date,
        Count = row.Count
    };

    private sealed class ChartPointRow
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }
}
