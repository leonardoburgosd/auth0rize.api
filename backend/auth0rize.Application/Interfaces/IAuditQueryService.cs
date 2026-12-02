using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface IAuditQueryService
{
    Task<PagedResponse<AuditEventResponse>> GetAuthenticationEventsAsync(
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
        CancellationToken cancellationToken = default);

    Task<AuditEventResponse?> GetAuthenticationEventAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<AdministrativeEventResponse>> GetAdministrativeEventsAsync(
        long? userId = null,
        long? targetUserId = null,
        long? domainId = null,
        long? companyId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        PaginationParams? pagination = null,
        CancellationToken cancellationToken = default);

    Task<DashboardActivityStatsResponse> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default);
}
