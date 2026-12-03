using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Security;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Auth0rize.Application.Services;

public sealed class ApplicationService : IApplicationService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IApplicationAccessService _applicationAccess;
    private readonly IConfiguration _configuration;

    public ApplicationService(IPostgresConnectionFactory db, IPasswordHasher passwordHasher, IApplicationAccessService applicationAccess, IConfiguration configuration)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _applicationAccess = applicationAccess;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    public Task<ApplicationResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        GetByIdInternalAsync(id, null, cancellationToken);

    public Task<ApplicationResponse> GetByIdAsync(long id, long viewerUserId, CancellationToken cancellationToken = default) =>
        GetByIdInternalAsync(id, viewerUserId, cancellationToken);

    private async Task<ApplicationResponse> GetByIdInternalAsync(long id, long? viewerUserId, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var app = await connection.QuerySingleOrDefaultAsync<Domain.Entities.Application>("SELECT * FROM application.application WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (app is null) throw new NotFoundException("Application", id);

        if (viewerUserId is long viewer && !await _applicationAccess.IsSuperAdminAsync(viewer, cancellationToken))
        {
            var managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewer, cancellationToken);
            if (!managed.Contains(id))
                throw new ForbiddenException("No administras esta aplicación.");
        }

        var redirectUris = await connection.QueryAsync<ApplicationRedirectUri>(
            ApplicationQueries.GetRedirectUris, new { ApplicationId = id });

        return new ApplicationResponse
        {
            Id = app.Id,
            Code = app.Code,
            Name = app.Name,
            Description = app.Description,
            ClientId = app.ClientId,
            IsConfidential = app.IsConfidential,
            IsActive = app.IsActive,
            RedirectUris = redirectUris.Select(u => new RedirectUriResponse
            {
                Id = u.Id,
                ApplicationId = u.ApplicationId,
                RedirectUri = u.RedirectUri,
                IsActive = u.IsActive
            }).ToList()
        };
    }

    public async Task<ApplicationResponse> GetByCodeAsync(Guid code, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var app = await connection.QuerySingleOrDefaultAsync<Domain.Entities.Application>("SELECT * FROM application.application WHERE code = @Code AND isdeleted = false", new { Code = code });
        if (app is null) throw new NotFoundException("Application", code);
        return new ApplicationResponse { Id = app.Id, Code = app.Code, Name = app.Name, Description = app.Description, ClientId = app.ClientId, IsConfidential = app.IsConfidential, IsActive = app.IsActive };
    }

    public async Task<ApplicationResponse> GetByClientIdAsync(string clientId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var app = await connection.QuerySingleOrDefaultAsync<Domain.Entities.Application>("SELECT * FROM application.application WHERE clientid = @ClientId AND isdeleted = false", new { ClientId = clientId });
        if (app is null) throw new NotFoundException("Application", clientId);
        return new ApplicationResponse { Id = app.Id, Code = app.Code, Name = app.Name, Description = app.Description, ClientId = app.ClientId, IsConfidential = app.IsConfidential, IsActive = app.IsActive };
    }

    public Task<PagedResponse<ApplicationResponse>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default) =>
        GetPagedInternalAsync(pagination, null, cancellationToken);

    public Task<PagedResponse<ApplicationResponse>> GetPagedAsync(PaginationParams pagination, long viewerUserId, CancellationToken cancellationToken = default) =>
        GetPagedInternalAsync(pagination, viewerUserId, cancellationToken);

    private async Task<PagedResponse<ApplicationResponse>> GetPagedInternalAsync(PaginationParams pagination, long? viewerUserId, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();

        var conditions = new List<string>();
        if (!string.IsNullOrEmpty(pagination.Search))
            conditions.Add("(name ILIKE @Search OR clientid ILIKE @Search)");
        conditions.Add("isdeleted = false");

        long[]? scopedIds = null;
        if (viewerUserId is long viewer && !await _applicationAccess.IsSuperAdminAsync(viewer, cancellationToken))
        {
            scopedIds = (await _applicationAccess.GetManagedApplicationIdsAsync(viewer, cancellationToken)).ToArray();
            if (scopedIds.Length == 0)
            {
                return new PagedResponse<ApplicationResponse>
                {
                    Items = Array.Empty<ApplicationResponse>(),
                    Page = pagination.Page,
                    PageSize = pagination.PageSize,
                    TotalItems = 0,
                    TotalPages = 0
                };
            }
            conditions.Add("id = ANY(@ScopedIds)");
        }

        var whereClause = "WHERE " + string.Join(" AND ", conditions);
        var parameters = new DynamicParameters();
        parameters.Add("Search", $"%{pagination.Search}%");
        if (scopedIds is not null)
            parameters.Add("ScopedIds", scopedIds);

        var totalItems = await connection.ExecuteScalarAsync<long>(
            $"SELECT COUNT(*) FROM application.application {whereClause}", parameters);

        parameters.Add("Limit", pagination.PageSize);
        parameters.Add("Offset", (pagination.Page - 1) * pagination.PageSize);

        var apps = await connection.QueryAsync<Domain.Entities.Application>(
            $"SELECT * FROM application.application {whereClause} ORDER BY name LIMIT @Limit OFFSET @Offset", parameters);

        return new PagedResponse<ApplicationResponse>
        {
            Items = apps.Select(a => new ApplicationResponse { Id = a.Id, Code = a.Code, Name = a.Name, Description = a.Description, ClientId = a.ClientId, IsConfidential = a.IsConfidential, IsActive = a.IsActive }).ToList(),
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize)
        };
    }

    public async Task<ApplicationResponse> CreateAsync(CreateApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var code = Guid.NewGuid();
        var clientId = string.IsNullOrWhiteSpace(request.ClientId) ? Guid.NewGuid().ToString("N") : request.ClientId.Trim();

        var clientIdTaken = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM application.application WHERE clientid = @ClientId AND isdeleted = false", new { ClientId = clientId });
        if (clientIdTaken > 0) throw new ConflictException("Client ID", $"'{clientId}' is already registered");

        var clientSecretHash = string.IsNullOrWhiteSpace(request.ClientSecret) ? null : _passwordHasher.HashPassword(request.ClientSecret);
        await connection.ExecuteAsync("INSERT INTO application.application (code, name, description, clientid, clientsecrethash, isconfidential, isactive, isdeleted) VALUES (@Code, @Name, @Description, @ClientId, @ClientSecretHash, @IsConfidential, @IsActive, false)", new { Code = code, request.Name, request.Description, ClientId = clientId, ClientSecretHash = clientSecretHash, request.IsConfidential, request.IsActive });
        var applicationId = await connection.ExecuteScalarAsync<long>("SELECT id FROM application.application WHERE code = @Code", new { Code = code });

        if (request.RedirectUris is not null)
        {
            foreach (var redirectUri in request.RedirectUris.Where(u => !string.IsNullOrWhiteSpace(u)))
                await connection.ExecuteAsync("INSERT INTO application.applicationredirecturi (applicationid, redirecturi, isactive) VALUES (@ApplicationId, @RedirectUri, true) ON CONFLICT DO NOTHING", new { ApplicationId = applicationId, RedirectUri = redirectUri });
        }

        if (request.ScopeIds is not null)
        {
            foreach (var scopeId in request.ScopeIds)
                await connection.ExecuteAsync("INSERT INTO application.applicationscope (applicationid, scopeid, isactive) VALUES (@ApplicationId, @ScopeId, true) ON CONFLICT DO NOTHING", new { ApplicationId = applicationId, ScopeId = scopeId });
        }

        if (request.DomainIds is not null)
        {
            foreach (var domainId in request.DomainIds)
                await connection.ExecuteAsync("INSERT INTO application.applicationdomain (applicationid, domainid, isactive) VALUES (@ApplicationId, @DomainId, true) ON CONFLICT (applicationid, domainid) DO UPDATE SET isactive = true", new { ApplicationId = applicationId, DomainId = domainId });
        }

        if (request.CompanyIds is not null)
        {
            foreach (var companyId in request.CompanyIds)
                await connection.ExecuteAsync("INSERT INTO application.applicationcompany (applicationid, companyid, isactive) VALUES (@ApplicationId, @CompanyId, true) ON CONFLICT (applicationid, companyid) DO UPDATE SET isactive = true", new { ApplicationId = applicationId, CompanyId = companyId });
        }

        return await GetByCodeAsync(code, cancellationToken);
    }

    public async Task<ApplicationResponse> UpdateAsync(long id, UpdateApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var app = await connection.QuerySingleOrDefaultAsync<Domain.Entities.Application>("SELECT * FROM application.application WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (app is null) throw new NotFoundException("Application", id);
        if (!string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            var clientSecretHash = _passwordHasher.HashPassword(request.ClientSecret);
            await connection.ExecuteAsync("UPDATE application.application SET name = @Name, description = @Description, clientsecrethash = @ClientSecretHash, isconfidential = @IsConfidential, isactive = @IsActive WHERE id = @Id", new { request.Name, request.Description, ClientSecretHash = clientSecretHash, request.IsConfidential, request.IsActive, Id = id });
        }
        else
        {
            await connection.ExecuteAsync("UPDATE application.application SET name = @Name, description = @Description, isconfidential = @IsConfidential, isactive = @IsActive WHERE id = @Id", new { request.Name, request.Description, request.IsConfidential, request.IsActive, Id = id });
        }
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La eliminación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync("UPDATE application.application SET isdeleted = true WHERE id = @Id", new { Id = id });
        if (affected == 0) throw new NotFoundException("Application", id);
    }

    public async Task<IReadOnlyList<RedirectUriResponse>> GetRedirectUrisAsync(long applicationId, long viewerUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var exists = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM application.application WHERE id = @Id AND isdeleted = false",
            new { Id = applicationId });
        if (exists == 0) throw new NotFoundException("Application", applicationId);

        if (!await _applicationAccess.IsSuperAdminAsync(viewerUserId, cancellationToken))
        {
            var managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewerUserId, cancellationToken);
            if (!managed.Contains(applicationId))
                throw new ForbiddenException("No administras esta aplicación.");
        }

        var redirectUris = await connection.QueryAsync<ApplicationRedirectUri>(
            ApplicationQueries.GetRedirectUris, new { ApplicationId = applicationId });

        return redirectUris.Select(u => new RedirectUriResponse
        {
            Id = u.Id,
            ApplicationId = u.ApplicationId,
            RedirectUri = u.RedirectUri,
            IsActive = u.IsActive
        }).ToList();
    }

    public async Task<RedirectUriResponse> AddRedirectUriAsync(CreateRedirectUriRequest request, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("INSERT INTO application.applicationredirecturi (applicationid, redirecturi, isactive) VALUES (@ApplicationId, @RedirectUri, true)", new { request.ApplicationId, request.RedirectUri });
        var created = await connection.QuerySingleOrDefaultAsync<ApplicationRedirectUri>("SELECT * FROM application.applicationredirecturi WHERE applicationid = @ApplicationId AND redirecturi = @RedirectUri ORDER BY id DESC LIMIT 1", new { request.ApplicationId, request.RedirectUri });
        return new RedirectUriResponse { Id = created!.Id, RedirectUri = created.RedirectUri, IsActive = created.IsActive };
    }

    public async Task RemoveRedirectUriAsync(long redirectUriId, long applicationId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM application.applicationredirecturi WHERE id = @Id AND applicationid = @ApplicationId", new { Id = redirectUriId, ApplicationId = applicationId });
    }

    public async Task<ScopeResponse> AddScopeAsync(long applicationId, short scopeId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("INSERT INTO application.applicationscope (applicationid, scopeid, isactive) VALUES (@ApplicationId, @ScopeId, true) ON CONFLICT DO NOTHING", new { ApplicationId = applicationId, ScopeId = scopeId });
        var scope = await connection.QuerySingleOrDefaultAsync<Scope>("SELECT * FROM application.scope WHERE id = @Id", new { Id = scopeId });
        return new ScopeResponse { Id = scope!.Id, Code = scope.Code, Name = scope.Name, Description = scope.Description, IsSystemScope = scope.IsSystemScope };
    }

    public async Task RemoveScopeAsync(long applicationId, short scopeId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM application.applicationscope WHERE applicationid = @ApplicationId AND scopeid = @ScopeId", new { ApplicationId = applicationId, ScopeId = scopeId });
    }

    public async Task AssignDomainAsync(long applicationId, long domainId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("INSERT INTO application.applicationdomain (applicationid, domainid, isactive) VALUES (@ApplicationId, @DomainId, true) ON CONFLICT (applicationid, domainid) DO UPDATE SET isactive = true", new { ApplicationId = applicationId, DomainId = domainId });
    }

    public async Task RemoveDomainAsync(long applicationId, long domainId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM application.applicationdomain WHERE applicationid = @ApplicationId AND domainid = @DomainId", new { ApplicationId = applicationId, DomainId = domainId });
    }

    public async Task AssignCompanyAsync(long applicationId, long companyId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("INSERT INTO application.applicationcompany (applicationid, companyid, isactive) VALUES (@ApplicationId, @CompanyId, true) ON CONFLICT (applicationid, companyid) DO UPDATE SET isactive = true", new { ApplicationId = applicationId, CompanyId = companyId });
    }

    public async Task RemoveCompanyAsync(long applicationId, long companyId, long performedByUserId, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de aplicaciones está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM application.applicationcompany WHERE applicationid = @ApplicationId AND companyid = @CompanyId", new { ApplicationId = applicationId, CompanyId = companyId });
    }

    public async Task AssignUserAsync(AssignApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken);

        if (!isSuperAdmin)
        {
            var managed = await _applicationAccess.GetManagedApplicationIdsAsync(performedByUserId, cancellationToken);
            if (!managed.Contains(request.ApplicationId))
                throw new ForbiddenException("No administras esta aplicación.");
            if (request.RoleId is not null || request.IsApplicationAdmin)
                throw new ForbiddenException("Solo el superadministrador puede otorgar el rol de administrador de aplicación.");
        }

        short? roleId = request.RoleId;
        if (request.IsApplicationAdmin)
        {
            roleId = await connection.ExecuteScalarAsync<short?>(
                "SELECT id FROM security.role WHERE code = 'APPLICATION_ADMIN' AND isactive = true");
            if (roleId is null)
                throw new ValidationException("RoleId", "El rol de administrador de aplicación no está configurado.");
        }

        if (roleId is short role)
        {
            var roleCode = await connection.ExecuteScalarAsync<string?>(
                "SELECT code FROM security.role WHERE id = @Id AND isactive = true", new { Id = role });
            if (!string.Equals(roleCode, "APPLICATION_ADMIN", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("RoleId", "El rol indicado no es un rol de administrador de aplicación.");
        }

        var target = await connection.QuerySingleOrDefaultAsync<UserLookup>(
            @"SELECT u.Id, ut.Code AS UserTypeCode, a.ClientId
              FROM security.user u
              INNER JOIN security.usertype ut ON ut.Id = u.UserTypeId
              CROSS JOIN application.application a
              WHERE u.Id = @UserId AND a.Id = @ApplicationId AND u.IsDeleted = FALSE AND a.IsDeleted = FALSE",
            new { request.UserId, request.ApplicationId });
        if (target is null) throw new NotFoundException("User or application was not found.");

        if (!isSuperAdmin && !string.Equals(target.UserTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Solo el superadministrador puede gestionar administradores.");

        if (string.Equals(target.ClientId, ApplicationAccessService.DashboardClientId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(target.UserTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("ApplicationId",
                "Los usuarios estándar no pueden autenticarse en el panel administrativo.");
        }

        await connection.ExecuteAsync(
            @"INSERT INTO security.userapplication (userid, applicationid, accesslevel, roleid, isactive, isdeleted)
              VALUES (@UserId, @ApplicationId, COALESCE(@AccessLevel, 'FULL'), @RoleId, true, false)
              ON CONFLICT (userid, applicationid) DO UPDATE SET
                  accesslevel = COALESCE(@AccessLevel, security.userapplication.accesslevel),
                  roleid = @RoleId,
                  isactive = true,
                  isdeleted = false",
            new { request.UserId, request.ApplicationId, request.AccessLevel, RoleId = roleId });
    }

    public async Task RemoveUserAsync(long userId, long applicationId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken);

        if (!isSuperAdmin)
        {
            var managed = await _applicationAccess.GetManagedApplicationIdsAsync(performedByUserId, cancellationToken);
            if (!managed.Contains(applicationId))
                throw new ForbiddenException("No administras esta aplicación.");
        }

        var target = await connection.QuerySingleOrDefaultAsync<UserLookup>(
            @"SELECT u.Id, ut.Code AS UserTypeCode, a.ClientId
              FROM security.user u
              INNER JOIN security.usertype ut ON ut.Id = u.UserTypeId
              CROSS JOIN application.application a
              WHERE u.Id = @UserId AND a.Id = @ApplicationId",
            new { UserId = userId, ApplicationId = applicationId });
        if (target is null) throw new NotFoundException("User or application was not found.");

        if (!isSuperAdmin && !string.Equals(target.UserTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Solo el superadministrador puede gestionar administradores.");

        if (string.Equals(target.ClientId, ApplicationAccessService.DashboardClientId, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(target.UserTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("No puedes quitar el acceso al panel administrativo de un administrador.");
        }

        await connection.ExecuteAsync("UPDATE security.userapplication SET isdeleted = true, isactive = false WHERE userid = @UserId AND applicationid = @ApplicationId", new { UserId = userId, ApplicationId = applicationId });
    }

    public Task<PagedResponse<object>> GetUsersAsync(long applicationId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        GetUsersInternalAsync(applicationId, pagination, null, cancellationToken);

    public Task<PagedResponse<object>> GetUsersAsync(long applicationId, PaginationParams pagination, long viewerUserId, CancellationToken cancellationToken = default) =>
        GetUsersInternalAsync(applicationId, pagination, viewerUserId, cancellationToken);

    private async Task<PagedResponse<object>> GetUsersInternalAsync(long applicationId, PaginationParams pagination, long? viewerUserId, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();

        if (viewerUserId is long viewer && !await _applicationAccess.IsSuperAdminAsync(viewer, cancellationToken))
        {
            var managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewer, cancellationToken);
            if (!managed.Contains(applicationId))
                throw new ForbiddenException("No administras esta aplicación.");
        }

        var totalItems = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM security.userapplication ua INNER JOIN security.user u ON u.id = ua.userid WHERE ua.applicationid = @ApplicationId AND ua.isdeleted = false", new { ApplicationId = applicationId });
        var users = await connection.QueryAsync("SELECT u.* FROM security.user u INNER JOIN security.userapplication ua ON ua.userid = u.id WHERE ua.applicationid = @ApplicationId AND ua.isdeleted = false ORDER BY u.firstname LIMIT @Limit OFFSET @Offset", new { ApplicationId = applicationId, Limit = pagination.PageSize, Offset = (pagination.Page - 1) * pagination.PageSize });
        return new PagedResponse<object> { Items = users.Cast<object>().ToList(), Page = pagination.Page, PageSize = pagination.PageSize, TotalItems = totalItems, TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize) };
    }

    private sealed class UserLookup
    {
        public long Id { get; init; }
        public string UserTypeCode { get; init; } = string.Empty;
        public string ClientId { get; init; } = string.Empty;
    }
}
