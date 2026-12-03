using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface IApplicationService
{
    Task<ApplicationResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> GetByIdAsync(long id, long viewerUserId, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> GetByCodeAsync(Guid code, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> GetByClientIdAsync(string clientId, CancellationToken cancellationToken = default);
    Task<PagedResponse<ApplicationResponse>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResponse<ApplicationResponse>> GetPagedAsync(PaginationParams pagination, long viewerUserId, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> CreateAsync(CreateApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> UpdateAsync(long id, UpdateApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RedirectUriResponse>> GetRedirectUrisAsync(long applicationId, long viewerUserId, CancellationToken cancellationToken = default);
    Task<RedirectUriResponse> AddRedirectUriAsync(CreateRedirectUriRequest request, long performedByUserId, CancellationToken cancellationToken = default);
    Task RemoveRedirectUriAsync(long redirectUriId, long applicationId, long performedByUserId, CancellationToken cancellationToken = default);
    Task<ScopeResponse> AddScopeAsync(long applicationId, short scopeId, long performedByUserId, CancellationToken cancellationToken = default);
    Task RemoveScopeAsync(long applicationId, short scopeId, long performedByUserId, CancellationToken cancellationToken = default);
    Task AssignDomainAsync(long applicationId, long domainId, long performedByUserId, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(long applicationId, long domainId, long performedByUserId, CancellationToken cancellationToken = default);
    Task AssignCompanyAsync(long applicationId, long companyId, long performedByUserId, CancellationToken cancellationToken = default);
    Task RemoveCompanyAsync(long applicationId, long companyId, long performedByUserId, CancellationToken cancellationToken = default);
    Task AssignUserAsync(AssignApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveUserAsync(long userId, long applicationId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<PagedResponse<object>> GetUsersAsync(long applicationId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResponse<object>> GetUsersAsync(long applicationId, PaginationParams pagination, long viewerUserId, CancellationToken cancellationToken = default);
}
