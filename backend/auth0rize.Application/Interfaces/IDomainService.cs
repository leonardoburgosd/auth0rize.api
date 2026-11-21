using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface IDomainService
{
    Task<DomainResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<DomainResponse> GetByCodeAsync(Guid code, CancellationToken cancellationToken = default);
    Task<DomainResponse> GetByEmailDomainAsync(string emailDomain, CancellationToken cancellationToken = default);
    Task<PagedResponse<DomainResponse>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<DomainResponse> CreateAsync(CreateDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<DomainResponse> UpdateAsync(long id, UpdateDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AssignUserAsync(AssignDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveUserAsync(long userId, long domainId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<PagedResponse<object>> GetUsersAsync(long domainId, PaginationParams pagination, CancellationToken cancellationToken = default);
}
