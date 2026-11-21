using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Data;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class RoleService : IRoleService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IAuditService _auditService;

    public RoleService(IPostgresConnectionFactory db, IAuditService auditService) { _db = db; _auditService = auditService; }

    public async Task<RoleResponse> GetByIdAsync(short id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var role = await connection.QuerySingleOrDefaultAsync<Role>("SELECT * FROM security.role WHERE id = @Id", new { Id = id });
        if (role is null) throw new NotFoundException("Role", id);
        return new RoleResponse { Id = role.Id, Code = role.Code, Name = role.Name, Scope = role.Scope, IsSystemRole = role.IsSystemRole, IsActive = role.IsActive };
    }

    public async Task<RoleResponse> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var role = await connection.QuerySingleOrDefaultAsync<Role>("SELECT * FROM security.role WHERE code = @Code", new { Code = code });
        if (role is null) throw new NotFoundException("Role", code);
        return new RoleResponse { Id = role.Id, Code = role.Code, Name = role.Name, Scope = role.Scope, IsSystemRole = role.IsSystemRole, IsActive = role.IsActive };
    }

    public async Task<IReadOnlyList<RoleResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var roles = await connection.QueryAsync<Role>("SELECT * FROM security.role WHERE isactive = true ORDER BY name");
        return roles.Select(r => new RoleResponse { Id = r.Id, Code = r.Code, Name = r.Name, Scope = r.Scope, IsSystemRole = r.IsSystemRole, IsActive = r.IsActive }).ToList();
    }

    public async Task<IReadOnlyList<RoleResponse>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var roles = await connection.QueryAsync<Role>("SELECT * FROM security.role WHERE scope = @Scope AND isactive = true", new { Scope = scope });
        return roles.Select(r => new RoleResponse { Id = r.Id, Code = r.Code, Name = r.Name, Scope = r.Scope, IsSystemRole = r.IsSystemRole, IsActive = r.IsActive }).ToList();
    }

    public async Task<PagedResponse<RoleResponse>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var totalItems = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM security.role");
        var roles = await connection.QueryAsync<Role>($"SELECT * FROM security.role ORDER BY name LIMIT @Limit OFFSET @Offset", new { Limit = pagination.PageSize, Offset = (pagination.Page - 1) * pagination.PageSize });
        return new PagedResponse<RoleResponse> { Items = roles.Select(r => new RoleResponse { Id = r.Id, Code = r.Code, Name = r.Name, Scope = r.Scope, IsSystemRole = r.IsSystemRole, IsActive = r.IsActive }).ToList(), Page = pagination.Page, PageSize = pagination.PageSize, TotalItems = totalItems, TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize) };
    }

    public async Task<RoleResponse> CreateAsync(CreateRoleRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var existing = await connection.QuerySingleOrDefaultAsync<Role>("SELECT * FROM security.role WHERE code = @Code", new { request.Code });
        if (existing is not null) throw new ConflictException("Role", $"Role with code '{request.Code}' already exists.");

        await connection.ExecuteAsync("INSERT INTO security.role (code, name, scope, issystemrole, isactive) VALUES (@Code, @Name, @Scope, false, true)", new { request.Code, request.Name, request.Scope });
        return await GetByCodeAsync(request.Code, cancellationToken);
    }

    public async Task<RoleResponse> UpdateAsync(short id, UpdateRoleRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var role = await connection.QuerySingleOrDefaultAsync<Role>("SELECT * FROM security.role WHERE id = @Id", new { Id = id });
        if (role is null) throw new NotFoundException("Role", id);
        if (role.IsSystemRole) throw new ForbiddenException("Cannot modify system roles.");
        await connection.ExecuteAsync("UPDATE security.role SET name = @Name WHERE id = @Id", new { request.Name, Id = id });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(short id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var role = await connection.QuerySingleOrDefaultAsync<Role>("SELECT * FROM security.role WHERE id = @Id", new { Id = id });
        if (role is null) throw new NotFoundException("Role", id);
        if (role.IsSystemRole) throw new ForbiddenException("Cannot delete system roles.");
        await connection.ExecuteAsync("UPDATE security.role SET isactive = false WHERE id = @Id", new { Id = id });
    }

    public async Task AddPermissionAsync(short roleId, short permissionId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("INSERT INTO security.rolepermission (roleid, permissionid) VALUES (@RoleId, @PermissionId) ON CONFLICT DO NOTHING", new { RoleId = roleId, PermissionId = permissionId });
    }

    public async Task RemovePermissionAsync(short roleId, short permissionId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM security.rolepermission WHERE roleid = @RoleId AND permissionid = @PermissionId", new { RoleId = roleId, PermissionId = permissionId });
    }
}
