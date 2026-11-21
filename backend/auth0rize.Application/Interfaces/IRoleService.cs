using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface IRoleService
{
    Task<RoleResponse> GetByIdAsync(short id, CancellationToken cancellationToken = default);
    Task<RoleResponse> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoleResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoleResponse>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default);
    Task<PagedResponse<RoleResponse>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<RoleResponse> CreateAsync(CreateRoleRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<RoleResponse> UpdateAsync(short id, UpdateRoleRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DeleteAsync(short id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AddPermissionAsync(short roleId, short permissionId, long performedByUserId, CancellationToken cancellationToken = default);
    Task RemovePermissionAsync(short roleId, short permissionId, long performedByUserId, CancellationToken cancellationToken = default);
}
