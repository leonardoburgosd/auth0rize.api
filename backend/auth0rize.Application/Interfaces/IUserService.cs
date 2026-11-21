using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface IUserService
{
    Task<UserResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<UserResponse> GetByIdAsync(long id, long viewerUserId, CancellationToken cancellationToken = default);
    Task<UserResponse> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<UserListResponse> GetPagedAsync(PaginationParams pagination, long viewerUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserApplicationResponse>> GetApplicationsAsync(long userId, long viewerUserId, CancellationToken cancellationToken = default);
    Task<UserResponse> CreateAsync(CreateUserRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<UserResponse> UpdateAsync(long id, UpdateUserRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DisableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task EnableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AssignRoleAsync(AssignRoleRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveRoleAsync(long userId, short roleId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AssignDomainAsync(AssignDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(long userId, long domainId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AssignCompanyAsync(AssignCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveCompanyAsync(long userId, long companyId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AssignApplicationAsync(AssignApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveApplicationAsync(long userId, long applicationId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
}
