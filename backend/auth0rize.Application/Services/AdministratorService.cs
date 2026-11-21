using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Mapping;
using Auth0rize.Domain.Enums;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Security;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class AdministratorService : IAdministratorService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditService _auditService;

    public AdministratorService(IPostgresConnectionFactory db, IPasswordHasher passwordHasher, IAuditService auditService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _auditService = auditService;
    }

    public async Task<UserResponse> CreateAsync(CreateAdministratorRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            if (await c.ExecuteScalarAsync<bool>(UserQueries.EmailExists, new { Email = request.Email }, t))
                throw new ConflictException("User", $"Email '{request.Email}' already exists.");
            if (await c.ExecuteScalarAsync<bool>(UserQueries.UserNameExists, new { UserName = request.UserName }, t))
                throw new ConflictException("User", $"Username '{request.UserName}' already exists.");

            var passwordHash = _passwordHasher.HashPassword(request.Password);
            var userId = await c.ExecuteScalarAsync<long>(UserQueries.Create, new
            {
                UserTypeId = (short)UserTypeEnum.Admin,
                request.Email,
                request.UserName,
                PasswordHash = passwordHash,
                request.FirstName,
                request.LastName,
                IsActive = true,
                IsConfirmed = true,
                IsDoubleFactorActive = false,
                IsSystemOwner = false,
                UserRegistration = (long?)performedByUserId
            }, t);

            if (request.DomainIds is not null)
            {
                foreach (var domainId in request.DomainIds)
                    await c.ExecuteAsync(UserDomainQueries.Create, new { UserId = userId, DomainId = domainId, RoleId = request.RoleId, IsActive = true, UserRegistration = performedByUserId }, t);
            }

            if (request.CompanyIds is not null)
            {
                foreach (var companyId in request.CompanyIds)
                    await c.ExecuteAsync(UserCompanyQueries.Create, new { UserId = userId, CompanyId = companyId, RoleId = request.RoleId, AccessLevel = "Admin", IsActive = true, UserRegistration = performedByUserId }, t);
            }

            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.ADMIN_CREATED,
                userId: performedByUserId,
                targetUserId: userId,
                entityType: "User",
                entityId: userId.ToString(),
                description: $"Created administrator {request.UserName}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);

            var created = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = userId });
            return EntityMapper.MapUser(created);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var users = await c.QueryAsync(UserQueries.GetPaged, new { Search = (string?)null, SearchPattern = (string?)null, PageSize = 1000, Offset = 0 });
        return users.Select(u => (UserResponse)EntityMapper.MapUser(u)).ToList();
    }

    public async Task<UserResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var user = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = id });
        if (user is null) throw new NotFoundException("User", id);
        return EntityMapper.MapUser(user);
    }

    public async Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var user = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = id }, t);
            if (user is null) throw new NotFoundException("User", id);
            if ((bool)user.IsSystemOwner) throw new ForbiddenException("Cannot delete the system owner.");

            await c.ExecuteAsync(UserQueries.SoftDelete, new { Id = id, UserDeleted = performedByUserId }, t);
            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.USER_DELETED,
                userId: performedByUserId,
                targetUserId: id,
                entityType: "User",
                entityId: id.ToString(),
                description: $"Deleted administrator {((string)user.UserName)}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task DisableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var user = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = id }, t);
            if (user is null) throw new NotFoundException("User", id);
            if ((bool)user.IsSystemOwner) throw new ForbiddenException("Cannot disable the system owner.");

            await c.ExecuteAsync("UPDATE security.user SET isactive = false, userupdate = @UserUpdate, dateupdate = NOW() WHERE id = @Id AND isdeleted = false", new { Id = id, UserUpdate = performedByUserId }, t);
            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.USER_DISABLED,
                userId: performedByUserId,
                targetUserId: id,
                entityType: "User",
                entityId: id.ToString(),
                description: $"Disabled administrator {((string)user.UserName)}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task EnableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var user = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = id }, t);
            if (user is null) throw new NotFoundException("User", id);

            await c.ExecuteAsync("UPDATE security.user SET isactive = true, userupdate = @UserUpdate, dateupdate = NOW() WHERE id = @Id AND isdeleted = false", new { Id = id, UserUpdate = performedByUserId }, t);
            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.USER_ENABLED,
                userId: performedByUserId,
                targetUserId: id,
                entityType: "User",
                entityId: id.ToString(),
                description: $"Enabled administrator {((string)user.UserName)}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }
}
