using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Dapper;
using Npgsql;

namespace Auth0rize.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditService _auditService;
    private readonly IApplicationAccessService _applicationAccess;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IPostgresConnectionFactory db,
        IPasswordHasher passwordHasher,
        IAuditService auditService,
        IApplicationAccessService applicationAccess,
        IConfiguration configuration,
        ILogger<UserService> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _auditService = auditService;
        _applicationAccess = applicationAccess;
        _configuration = configuration;
        _logger = logger;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    private static bool IsDemoUser(User user) =>
        string.Equals(user.Email, "admin@demo.auth0rize.com", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.Email, "admin.portal@demo.auth0rize.com", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.Email, "user.portal@demo.auth0rize.com", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.UserName, "admin", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.UserName, "admin.portal", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.UserName, "user.portal", StringComparison.OrdinalIgnoreCase);

    public Task<UserResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        GetByIdInternalAsync(id, null, cancellationToken);

    public Task<UserResponse> GetByIdAsync(long id, long viewerUserId, CancellationToken cancellationToken = default) =>
        GetByIdInternalAsync(id, viewerUserId, cancellationToken);

    public async Task<UserResponse> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>(
            @"SELECT u.*, ut.code AS ""UserTypeCode"", ut.name AS ""UserTypeName""
              FROM security.user u
              LEFT JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.email = @Email AND u.isdeleted = false", new { Email = email });
        if (user is null) throw new NotFoundException("User", email);
        return MapToResponse(user);
    }

    private async Task<UserResponse> GetByIdInternalAsync(long id, long? viewerUserId, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>(
            @"SELECT u.*, ut.code AS ""UserTypeCode"", ut.name AS ""UserTypeName""
              FROM security.user u
              LEFT JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.id = @Id AND u.isdeleted = false", new { Id = id });
        if (user is null) throw new NotFoundException("User", id);

        if (viewerUserId is long viewerId)
        {
            await EnsureCanViewUserAsync(connection, viewerId, user);
        }

        var applications = await LoadApplicationsAsync(connection, [id]);
        return MapToResponse(user, applications.GetValueOrDefault(id));
    }

    public async Task<UserListResponse> GetPagedAsync(PaginationParams pagination, long viewerUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(viewerUserId, cancellationToken);
        var managedApplications = isSuperAdmin
            ? Array.Empty<long>()
            : (await _applicationAccess.GetManagedApplicationIdsAsync(viewerUserId, cancellationToken)).ToArray();

        var conditions = new List<string> { "u.isdeleted = false" };
        var parameters = new DynamicParameters();

        if (!string.IsNullOrEmpty(pagination.Search))
        {
            conditions.Add("(u.email ILIKE @Search OR u.username ILIKE @Search OR u.firstname ILIKE @Search OR u.lastname ILIKE @Search)");
            parameters.Add("Search", $"%{pagination.Search}%");
        }

        if (!isSuperAdmin)
        {
            // Un administrador de aplicación solo ve usuarios estándar de su alcance.
            conditions.Add("ut.code = 'USER'");

            if (managedApplications.Length == 0)
            {
                conditions.Add("FALSE");
            }
            else
            {
                conditions.Add(
                    @"EXISTS (
                        SELECT 1
                        FROM security.userapplication scope
                        WHERE scope.userid = u.id
                          AND scope.isactive = TRUE
                          AND scope.isdeleted = FALSE
                          AND scope.applicationid = ANY(@ManagedApplicationIds)
                    )");
                parameters.Add("ManagedApplicationIds", managedApplications);
            }
        }

        if (pagination.ApplicationId is long filterApplicationId)
        {
            conditions.Add(
                @"EXISTS (
                    SELECT 1
                    FROM security.userapplication filterapp
                    WHERE filterapp.userid = u.id
                      AND filterapp.isactive = TRUE
                      AND filterapp.isdeleted = FALSE
                      AND filterapp.applicationid = @FilterApplicationId
                )");
            parameters.Add("FilterApplicationId", filterApplicationId);
        }

        var whereClause = "WHERE " + string.Join(" AND ", conditions);
        const string fromClause = """
            FROM security.user u
            LEFT JOIN security.usertype ut ON ut.id = u.usertypeid
            """;

        var totalItems = await connection.ExecuteScalarAsync<long>(
            $"SELECT COUNT(*) {fromClause} {whereClause}", parameters);

        var offset = (pagination.Page - 1) * pagination.PageSize;
        parameters.Add("Limit", pagination.PageSize);
        parameters.Add("Offset", offset);

        var users = (await connection.QueryAsync<User>(
            $@"SELECT u.*, ut.code AS ""UserTypeCode"", ut.name AS ""UserTypeName""
              {fromClause}
              {whereClause}
              ORDER BY u.firstname {(pagination.SortDescending ? "DESC" : "ASC")}
              LIMIT @Limit OFFSET @Offset", parameters)).ToList();

        var applications = await LoadApplicationsAsync(connection, users.Select(u => u.Id));

        return new UserListResponse
        {
            Users = users.Select(u => MapToResponse(u, applications.GetValueOrDefault(u.Id))).ToList(),
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize)
        };
    }

    public async Task<IReadOnlyList<UserApplicationResponse>> GetApplicationsAsync(long userId, long viewerUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>(
            @"SELECT u.*, ut.code AS ""UserTypeCode"", ut.name AS ""UserTypeName""
              FROM security.user u
              LEFT JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.id = @Id AND u.isdeleted = false", new { Id = userId });
        if (user is null) throw new NotFoundException("User", userId);

        await EnsureCanViewUserAsync(connection, viewerUserId, user);
        var applications = await LoadApplicationsAsync(connection, [userId]);
        return applications.GetValueOrDefault(userId) ?? Array.Empty<UserApplicationResponse>();
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken);

        var newTypeCode = await connection.ExecuteScalarAsync<string?>(
            "SELECT code FROM security.usertype WHERE id = @Id AND isactive = true", new { Id = request.UserTypeId });
        if (newTypeCode is null)
            throw new ValidationException("UserTypeId", "El tipo de usuario indicado no existe o está inactivo.");

        if (!isSuperAdmin)
        {
            if (!string.Equals(newTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Solo el superadministrador puede crear administradores.");

            if (request.ApplicationIds is null || request.ApplicationIds.Count == 0)
                throw new ValidationException("ApplicationIds", "Debes asignar al menos una aplicación al usuario.");
        }
        else if (string.Equals(newTypeCode, "USER", StringComparison.OrdinalIgnoreCase) &&
                 (request.ApplicationIds is null || request.ApplicationIds.Count == 0))
        {
            throw new ValidationException("ApplicationIds", "Debes asignar al menos una aplicación al usuario.");
        }

        if (request.ApplicationIds is not null)
        {
            await ValidateApplicationIdsAsync(
                connection, performedByUserId, newTypeCode, request.ApplicationIds,
                isSuperAdmin, cancellationToken);
        }

        var emailExists = await connection.ExecuteScalarAsync<bool>("SELECT COUNT(*) FROM security.user WHERE email = @Email", new { request.Email });
        if (emailExists) throw new ConflictException("User", $"Email '{request.Email}' is already registered.");

        var userNameExists = await connection.ExecuteScalarAsync<bool>("SELECT COUNT(*) FROM security.user WHERE username = @UserName", new { request.UserName });
        if (userNameExists) throw new ConflictException("User", $"Username '{request.UserName}' is already taken.");

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var userId = await connection.ExecuteScalarAsync<long>(
            @"INSERT INTO security.user (email, username, passwordhash, firstname, lastname, usertypeid, isactive, isconfirmed, isdoublefactoractive, issystemowner, isdeleted)
              VALUES (@Email, @UserName, @PasswordHash, @FirstName, @LastName, @UserTypeId, @IsActive, false, false, false, false) RETURNING id",
            new { request.Email, request.UserName, PasswordHash = passwordHash, request.FirstName, request.LastName, request.UserTypeId, request.IsActive });

        if (request.ApplicationIds is not null)
        {
            await ReplaceApplicationsAsync(
                connection, userId, newTypeCode, request.ApplicationIds,
                performedByUserId, isSuperAdmin, cancellationToken);
        }
        else if (!string.Equals(newTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
        {
            await EnsureDashboardAccessAsync(connection, userId);
        }

        await _auditService.LogAdministrativeEventAsync(
            Domain.Enums.AdministrativeEventType.USER_CREATED, userId: performedByUserId,
            targetUserId: userId, entityType: "User", entityId: userId.ToString(),
            description: $"Created user {request.Email}", ipAddress: ipAddress, userAgent: userAgent,
            cancellationToken: cancellationToken);

        return await GetByIdAsync(userId, cancellationToken);
    }

    public async Task<UserResponse> UpdateAsync(long id, UpdateUserRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (user is null) throw new NotFoundException("User", id);

        if (IsDemoMode())
            throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, isSuperAdmin);

        var currentTypeCode = await connection.ExecuteScalarAsync<string?>(
            "SELECT code FROM security.usertype WHERE id = @Id", new { Id = user.UserTypeId });
        var targetTypeCode = currentTypeCode;

        if (request.UserTypeId is short newUserTypeId && newUserTypeId != user.UserTypeId)
        {
            var newTypeCode = await connection.ExecuteScalarAsync<string?>(
                "SELECT code FROM security.usertype WHERE id = @Id AND isactive = true", new { Id = newUserTypeId });
            if (newTypeCode is null)
                throw new ValidationException("UserTypeId", "El tipo de usuario indicado no existe o está inactivo.");

            if (!isSuperAdmin)
                throw new ForbiddenException("Solo el superadministrador puede cambiar el tipo de un usuario.");

            if (user.IsSystemOwner)
                throw new ForbiddenException("No puedes cambiar el rango del propietario del sistema. Transfiere primero la propiedad desde la página de Transferencia.");

            var isDemotingSuperAdmin =
                string.Equals(currentTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(newTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase);

            if (isDemotingSuperAdmin)
            {
                var otherSuperAdmins = await connection.ExecuteScalarAsync<int>(
                    @"SELECT COUNT(*)
                      FROM security.user u
                      INNER JOIN security.usertype ut ON ut.id = u.usertypeid
                      WHERE ut.code = 'SUPERADMIN'
                        AND u.isactive = true
                        AND u.isdeleted = false
                        AND u.id <> @Id", new { Id = id });

                if (otherSuperAdmins == 0)
                    throw new ForbiddenException("No puedes quitar el rango al único superadministrador activo. Crea otro superadministrador y vuelve a intentarlo.");
            }

            targetTypeCode = newTypeCode;
        }

        if (request.ApplicationIds is not null)
        {
            await ValidateApplicationIdsAsync(
                connection, performedByUserId, targetTypeCode ?? "USER", request.ApplicationIds,
                isSuperAdmin, cancellationToken);
        }

        await connection.ExecuteAsync(
            @"UPDATE security.user
              SET email = @Email,
                  username = @UserName,
                  firstname = @FirstName,
                  lastname = @LastName,
                  isactive = @IsActive,
                  usertypeid = COALESCE(CAST(@UserTypeId AS smallint), usertypeid),
                  userupdate = @PerformedBy,
                  dateupdate = NOW()
              WHERE id = @Id",
            new { request.Email, request.UserName, request.FirstName, request.LastName, request.IsActive, request.UserTypeId, PerformedBy = performedByUserId, Id = id });

        if (request.ApplicationIds is not null)
        {
            if (string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase) &&
                request.ApplicationIds.Count == 0)
            {
                throw new ValidationException("ApplicationIds", "El usuario debe conservar al menos una aplicación.");
            }

            await ReplaceApplicationsAsync(
                connection, id, targetTypeCode ?? "USER", request.ApplicationIds,
                performedByUserId, isSuperAdmin, cancellationToken);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La eliminación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (user is null) throw new NotFoundException("User", id);
        if (user.IsSystemOwner) throw new ForbiddenException("Cannot delete system owner.");

        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));
        await connection.ExecuteAsync("UPDATE security.user SET isdeleted = true WHERE id = @Id", new { Id = id });
    }

    public async Task DisableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (user is null) throw new NotFoundException("User", id);
        if (user.IsSystemOwner) throw new ForbiddenException("No puedes deshabilitar al propietario del sistema.");

        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));
        await connection.ExecuteAsync("UPDATE security.user SET isactive = false WHERE id = @Id AND isdeleted = false", new { Id = id });
    }

    public async Task EnableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (user is null) throw new NotFoundException("User", id);

        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));
        await connection.ExecuteAsync("UPDATE security.user SET isactive = true WHERE id = @Id AND isdeleted = false", new { Id = id });
    }

    public async Task AssignRoleAsync(AssignRoleRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = request.UserId });
        if (user is null) throw new NotFoundException("User", request.UserId);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));

        var affected = await connection.ExecuteAsync(
            "UPDATE security.userdomain SET roleid = @RoleId WHERE userid = @UserId AND isactive = true AND isdeleted = false",
            new { request.UserId, request.RoleId });
        if (affected == 0)
            throw new ValidationException("DomainId", "El usuario no tiene dominios activos a los que aplicar el rol.");
    }

    public async Task RemoveRoleAsync(long userId, short roleId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = userId });
        if (user is null) throw new NotFoundException("User", userId);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));
        await connection.ExecuteAsync("DELETE FROM security.userdomain WHERE userid = @UserId AND roleid = @RoleId", new { UserId = userId, RoleId = roleId });
    }

    public async Task AssignDomainAsync(AssignDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = request.UserId });
        if (user is null) throw new NotFoundException("User", request.UserId);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));

        await connection.ExecuteAsync(
            @"INSERT INTO security.userdomain (userid, domainid, roleid, isactive, isdeleted)
              VALUES (@UserId, @DomainId, @RoleId, true, false) ON CONFLICT (userid, domainid) DO UPDATE SET isactive = true, isdeleted = false",
            new { request.UserId, request.DomainId, request.RoleId });
    }

    public async Task RemoveDomainAsync(long userId, long domainId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = userId });
        if (user is null) throw new NotFoundException("User", userId);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));
        await connection.ExecuteAsync("UPDATE security.userdomain SET isdeleted = true WHERE userid = @UserId AND domainid = @DomainId", new { UserId = userId, DomainId = domainId });
    }

    public async Task AssignCompanyAsync(AssignCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = request.UserId });
        if (user is null) throw new NotFoundException("User", request.UserId);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));

        await connection.ExecuteAsync(
            @"INSERT INTO security.usercompany (userid, companyid, roleid, accesslevel, isactive, isdeleted)
              VALUES (@UserId, @CompanyId, @RoleId, @AccessLevel, true, false)
              ON CONFLICT (userid, companyid) DO UPDATE SET roleid = COALESCE(@RoleId, roleid), accesslevel = COALESCE(@AccessLevel, accesslevel), isactive = true, isdeleted = false",
            new { request.UserId, request.CompanyId, request.RoleId, request.AccessLevel });
    }

    public async Task RemoveCompanyAsync(long userId, long companyId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = userId });
        if (user is null) throw new NotFoundException("User", userId);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken));
        await connection.ExecuteAsync("UPDATE security.usercompany SET isdeleted = true WHERE userid = @UserId AND companyid = @CompanyId", new { UserId = userId, CompanyId = companyId });
    }

    public async Task AssignApplicationAsync(AssignApplicationRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = request.UserId });
        if (user is null) throw new NotFoundException("User", request.UserId);

        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, isSuperAdmin);

        if (!isSuperAdmin)
        {
            var targetTypeCode = await connection.ExecuteScalarAsync<string?>(
                @"SELECT ut.code
                  FROM security.user u
                  INNER JOIN security.usertype ut ON ut.id = u.usertypeid
                  WHERE u.id = @Id", new { Id = request.UserId });
            if (!string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Solo el superadministrador puede gestionar administradores.");
        }

        var roleId = await ResolveApplicationRoleIdAsync(connection, request, isSuperAdmin);
        await ValidateApplicationAssignmentAsync(
            connection, performedByUserId, request.UserId, request.ApplicationId,
            roleId, isSuperAdmin, cancellationToken);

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

    public async Task RemoveApplicationAsync(long userId, long applicationId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de usuarios está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = userId });
        if (user is null) throw new NotFoundException("User", userId);

        var isSuperAdmin = await _applicationAccess.IsSuperAdminAsync(performedByUserId, cancellationToken);
        await EnsureCanManageUserAsync(connection, performedByUserId, user, isSuperAdmin);

        var targetTypeCode = await connection.ExecuteScalarAsync<string?>(
            "SELECT code FROM security.usertype WHERE id = @Id", new { Id = user.UserTypeId });

        if (!isSuperAdmin && !string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Solo el superadministrador puede gestionar administradores.");

        var app = await connection.QuerySingleOrDefaultAsync<ApplicationLookup>(
            "SELECT id AS Id, clientid AS ClientId FROM application.application WHERE id = @Id AND isdeleted = false",
            new { Id = applicationId });
        if (app is null) throw new NotFoundException("Application", applicationId);

        if (string.Equals(app.ClientId, ApplicationAccessService.DashboardClientId, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("No puedes quitar el acceso al panel administrativo de un administrador.");
        }

        await connection.ExecuteAsync(
            "UPDATE security.userapplication SET isdeleted = true, isactive = false WHERE userid = @UserId AND applicationid = @ApplicationId",
            new { UserId = userId, ApplicationId = applicationId });
    }

    private static async Task<short?> ResolveApplicationRoleIdAsync(
        NpgsqlConnection connection,
        AssignApplicationRequest request,
        bool isSuperAdmin)
    {
        if (request.IsApplicationAdmin)
        {
            if (!isSuperAdmin)
                throw new ForbiddenException("Solo el superadministrador puede otorgar el rol de administrador de aplicación.");

            var id = await connection.ExecuteScalarAsync<short?>(
                "SELECT id FROM security.role WHERE code = 'APPLICATION_ADMIN' AND isactive = true");
            if (id is null)
                throw new ValidationException("RoleId", "El rol de administrador de aplicación no está configurado.");

            return id;
        }

        return request.RoleId;
    }

    private async Task ReplaceApplicationsAsync(
        NpgsqlConnection connection,
        long userId,
        string targetTypeCode,
        IReadOnlyList<long> applicationIds,
        long performedByUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        var ids = applicationIds.Distinct().ToArray();

        foreach (var applicationId in ids)
        {
            await ValidateApplicationAssignmentAsync(
                connection, performedByUserId, userId, applicationId,
                roleId: null, isSuperAdmin, cancellationToken);
        }

        if (ids.Length == 0)
        {
            await connection.ExecuteAsync(
                "UPDATE security.userapplication SET isdeleted = true, isactive = false WHERE userid = @UserId AND roleid IS NULL",
                new { UserId = userId });
        }
        else
        {
            await connection.ExecuteAsync(
                @"UPDATE security.userapplication
                  SET isdeleted = true, isactive = false
                  WHERE userid = @UserId
                    AND roleid IS NULL
                    AND applicationid <> ALL(@ApplicationIds)",
                new { UserId = userId, ApplicationIds = ids });
        }

        foreach (var applicationId in ids)
        {
            await connection.ExecuteAsync(
                @"INSERT INTO security.userapplication (userid, applicationid, accesslevel, isactive, isdeleted)
                  VALUES (@UserId, @ApplicationId, 'FULL', true, false)
                  ON CONFLICT (userid, applicationid) DO UPDATE SET isactive = true, isdeleted = false",
                new { UserId = userId, ApplicationId = applicationId });
        }

        if (!string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
        {
            await EnsureDashboardAccessAsync(connection, userId);
        }
    }

    private async Task EnsureDashboardAccessAsync(NpgsqlConnection connection, long userId)
    {
        await connection.ExecuteAsync(
            @"INSERT INTO security.userapplication (userid, applicationid, accesslevel, isactive, isdeleted)
              SELECT @UserId, a.id, 'FULL', true, false
              FROM application.application a
              WHERE a.clientid = @ClientId AND a.isdeleted = false AND a.isactive = true
              ON CONFLICT (userid, applicationid) DO UPDATE SET isactive = true, isdeleted = false",
            new { UserId = userId, ClientId = ApplicationAccessService.DashboardClientId });
    }

    private async Task ValidateApplicationIdsAsync(
        NpgsqlConnection connection,
        long viewerUserId,
        string targetTypeCode,
        IReadOnlyList<long> applicationIds,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<long>? managed = null;
        if (!isSuperAdmin)
        {
            managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewerUserId, cancellationToken);
        }

        foreach (var applicationId in applicationIds.Distinct())
        {
            var app = await connection.QuerySingleOrDefaultAsync<ApplicationLookup>(
                "SELECT id AS Id, clientid AS ClientId FROM application.application WHERE id = @Id AND isdeleted = false AND isactive = true",
                new { Id = applicationId });
            if (app is null) throw new NotFoundException("Application", applicationId);

            if (managed is not null && !managed.Contains(applicationId))
                throw new ForbiddenException("No administras esta aplicación.");

            if (string.Equals(app.ClientId, ApplicationAccessService.DashboardClientId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("ApplicationId",
                    "Los usuarios estándar no pueden autenticarse en el panel administrativo. Asígnales una aplicación de negocio.");
            }
        }
    }

    private async Task ValidateApplicationAssignmentAsync(
        NpgsqlConnection connection,
        long viewerUserId,
        long targetUserId,
        long applicationId,
        short? roleId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        var app = await connection.QuerySingleOrDefaultAsync<ApplicationLookup>(
            "SELECT id AS Id, clientid AS ClientId FROM application.application WHERE id = @Id AND isdeleted = false AND isactive = true",
            new { Id = applicationId });
        if (app is null) throw new NotFoundException("Application", applicationId);

        if (!isSuperAdmin)
        {
            if (roleId is not null)
                throw new ForbiddenException("Solo el superadministrador puede otorgar el rol de administrador de aplicación.");

            var managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewerUserId, cancellationToken);
            if (!managed.Contains(applicationId))
                throw new ForbiddenException("No administras esta aplicación.");
        }

        if (roleId is short role)
        {
            var roleCode = await connection.ExecuteScalarAsync<string?>(
                "SELECT code FROM security.role WHERE id = @Id AND isactive = true", new { Id = role });
            if (!string.Equals(roleCode, "APPLICATION_ADMIN", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("RoleId", "El rol indicado no es un rol de administrador de aplicación.");
        }

        var targetTypeCode = await connection.ExecuteScalarAsync<string?>(
            @"SELECT ut.code
              FROM security.user u
              INNER JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.id = @Id", new { Id = targetUserId });

        if (string.Equals(app.ClientId, ApplicationAccessService.DashboardClientId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("ApplicationId",
                "Los usuarios estándar no pueden autenticarse en el panel administrativo. Asígnales una aplicación de negocio.");
        }
    }

    private async Task EnsureCanViewUserAsync(NpgsqlConnection connection, long viewerUserId, User target)
    {
        if (await _applicationAccess.IsSuperAdminAsync(viewerUserId))
            return;

        if (!string.Equals(target.UserTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Solo el superadministrador puede ver administradores.");

        var managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewerUserId);
        if (managed.Count == 0)
            throw new ForbiddenException("No tienes aplicaciones asignadas para administrar.");

        var isVisible = await connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(
                SELECT 1
                FROM security.userapplication target
                WHERE target.userid = @TargetUserId
                  AND target.isactive = TRUE
                  AND target.isdeleted = FALSE
                  AND target.applicationid = ANY(@ManagedApplicationIds))",
            new { TargetUserId = target.Id, ManagedApplicationIds = managed.ToArray() });

        if (!isVisible)
            throw new ForbiddenException("El usuario está fuera de tu alcance.");
    }

    private async Task EnsureCanManageUserAsync(NpgsqlConnection connection, long viewerUserId, User target, bool isSuperAdmin)
    {
        if (isSuperAdmin)
            return;

        var targetTypeCode = await connection.ExecuteScalarAsync<string?>(
            @"SELECT ut.code
              FROM security.user u
              INNER JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.id = @Id", new { Id = target.Id });

        if (!string.Equals(targetTypeCode, "USER", StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Solo el superadministrador puede gestionar administradores.");

        var managed = await _applicationAccess.GetManagedApplicationIdsAsync(viewerUserId);
        if (managed.Count == 0)
            throw new ForbiddenException("No tienes aplicaciones asignadas para administrar.");

        var isInScope = await connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(
                SELECT 1
                FROM security.userapplication target
                WHERE target.userid = @TargetUserId
                  AND target.isactive = TRUE
                  AND target.isdeleted = FALSE
                  AND target.applicationid = ANY(@ManagedApplicationIds))",
            new { TargetUserId = target.Id, ManagedApplicationIds = managed.ToArray() });

        if (!isInScope)
            throw new ForbiddenException("El usuario está fuera de tu alcance.");
    }

    private static async Task<Dictionary<long, IReadOnlyList<UserApplicationResponse>>> LoadApplicationsAsync(
        NpgsqlConnection connection,
        IEnumerable<long> userIds)
    {
        var ids = userIds.Distinct().ToArray();
        if (ids.Length == 0)
            return new Dictionary<long, IReadOnlyList<UserApplicationResponse>>();

        var rows = await connection.QueryAsync<UserApplicationRow>(
            @"SELECT ua.UserId,
                     ua.ApplicationId,
                     a.Name AS ApplicationName,
                     a.ClientId,
                     ua.AccessLevel,
                     ua.IsActive,
                     CASE WHEN r.Code = 'APPLICATION_ADMIN' THEN TRUE ELSE FALSE END AS IsAdmin
              FROM security.UserApplication ua
              INNER JOIN application.Application a ON a.Id = ua.ApplicationId
              LEFT JOIN security.Role r ON r.Id = ua.RoleId
              WHERE ua.UserId = ANY(@UserIds)
                AND ua.IsDeleted = FALSE
                AND a.IsDeleted = FALSE
              ORDER BY a.Name",
            new { UserIds = ids });

        return rows
            .GroupBy(r => r.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<UserApplicationResponse>)g.Select(r => new UserApplicationResponse
                {
                    ApplicationId = r.ApplicationId,
                    ApplicationName = r.ApplicationName,
                    ClientId = r.ClientId,
                    AccessLevel = r.AccessLevel,
                    IsAdmin = r.IsAdmin,
                    IsActive = r.IsActive
                }).ToList());
    }

    private static UserResponse MapToResponse(User user, IReadOnlyList<UserApplicationResponse>? applications = null) => new()
    {
        Id = user.Id, UserTypeId = user.UserTypeId, Email = user.Email, UserName = user.UserName,
        FirstName = user.FirstName, LastName = user.LastName, IsActive = user.IsActive,
        IsConfirmed = user.IsConfirmed, IsDoubleFactorActive = user.IsDoubleFactorActive,
        IsSystemOwner = user.IsSystemOwner, LastLoginDate = user.LastLoginDate,
        RegistrationDate = user.RegistrationDate,
        UserTypeCode = user.UserTypeCode, UserTypeName = user.UserTypeName,
        Applications = applications ?? Array.Empty<UserApplicationResponse>()
    };

    private sealed class ApplicationLookup
    {
        public long Id { get; init; }
        public string ClientId { get; init; } = string.Empty;
    }

    private sealed class UserApplicationRow
    {
        public long UserId { get; init; }
        public long ApplicationId { get; init; }
        public string ApplicationName { get; init; } = string.Empty;
        public string ClientId { get; init; } = string.Empty;
        public string AccessLevel { get; init; } = "FULL";
        public bool IsActive { get; init; }
        public bool IsAdmin { get; init; }
    }
}
