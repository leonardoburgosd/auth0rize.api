using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Dapper;
using Npgsql;

namespace Auth0rize.Application.Services;

public sealed class ApplicationAccessService(IPostgresConnectionFactory db) : IApplicationAccessService
{
    public const string DashboardClientId = "auth0rize-dashboard";

    private sealed class UserAccessContext
    {
        public long Id { get; init; }
        public bool IsSystemOwner { get; init; }
        public string UserTypeCode { get; init; } = string.Empty;
    }

    public async Task EnsureCanAuthenticateAsync(long userId, string clientId, CancellationToken cancellationToken = default)
    {
        var context = await GetContextAsync(userId, cancellationToken);
        if (context is null)
            throw new UnauthorizedException("User is not active.");

        var application = await GetApplicationAsync(clientId, cancellationToken);
        if (application is null)
            throw new NotFoundException("Application", clientId);

        if (IsDashboard(application.ClientId))
        {
            if (IsPanelRole(context))
                return;

            throw new ForbiddenException(
                "Los usuarios estándar deben iniciar sesión desde la aplicación que tienen asignada, no desde el panel administrativo.");
        }

        if (IsSuperAdmin(context))
            return;

        var hasAccess = await HasApplicationRowAsync(userId, application.Id, cancellationToken);
        if (!hasAccess)
            throw new ForbiddenException("No tienes acceso a esta aplicación.");
    }

    public async Task<bool> CanAuthenticateAsync(long userId, string clientId, CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureCanAuthenticateAsync(userId, clientId, cancellationToken);
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<long>> GetManagedApplicationIdsAsync(long userId, CancellationToken cancellationToken = default)
    {
        using var connection = db.CreateConnection();
        var ids = await connection.QueryAsync<long>(
            @"SELECT ua.ApplicationId
              FROM security.UserApplication ua
              INNER JOIN security.Role r ON r.Id = ua.RoleId
              WHERE ua.UserId = @UserId
                AND ua.IsActive = TRUE
                AND ua.IsDeleted = FALSE
                AND r.Code = 'APPLICATION_ADMIN'",
            new { UserId = userId });

        return ids.ToList();
    }

    public async Task<IReadOnlyList<long>> GetAssignableApplicationIdsAsync(long userId, CancellationToken cancellationToken = default)
    {
        var context = await GetContextAsync(userId, cancellationToken);
        if (context is null)
            return Array.Empty<long>();

        using var connection = db.CreateConnection();
        if (IsSuperAdmin(context))
        {
            var all = await connection.QueryAsync<long>(
                "SELECT Id FROM application.Application WHERE IsDeleted = FALSE AND IsActive = TRUE");
            return all.ToList();
        }

        return await GetManagedApplicationIdsAsync(userId, cancellationToken);
    }

    public async Task<bool> IsSuperAdminAsync(long userId, CancellationToken cancellationToken = default)
    {
        var context = await GetContextAsync(userId, cancellationToken);
        return context is not null && IsSuperAdmin(context);
    }

    public async Task<bool> IsPanelUserAsync(long userId, CancellationToken cancellationToken = default)
    {
        var context = await GetContextAsync(userId, cancellationToken);
        return context is not null && IsPanelRole(context);
    }

    private async Task<UserAccessContext?> GetContextAsync(long userId, CancellationToken cancellationToken)
    {
        using var connection = db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserAccessContext>(
            @"SELECT u.Id, u.IsSystemOwner, ut.Code AS UserTypeCode
              FROM security.""user"" u
              INNER JOIN security.UserType ut ON ut.Id = u.UserTypeId
              WHERE u.Id = @UserId AND u.IsDeleted = FALSE AND u.IsActive = TRUE",
            new { UserId = userId });
    }

    private async Task<ApplicationInfo?> GetApplicationAsync(string clientId, CancellationToken cancellationToken)
    {
        using var connection = db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ApplicationInfo>(
            @"SELECT Id, ClientId
              FROM application.Application
              WHERE ClientId = @ClientId AND IsDeleted = FALSE AND IsActive = TRUE",
            new { ClientId = clientId });
    }

    private async Task<bool> HasApplicationRowAsync(long userId, long applicationId, CancellationToken cancellationToken)
    {
        using var connection = db.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(
                SELECT 1
                FROM security.UserApplication
                WHERE UserId = @UserId
                  AND ApplicationId = @ApplicationId
                  AND IsActive = TRUE
                  AND IsDeleted = FALSE)",
            new { UserId = userId, ApplicationId = applicationId });
    }

    private static bool IsDashboard(string clientId) =>
        string.Equals(clientId, DashboardClientId, StringComparison.OrdinalIgnoreCase);

    private static bool IsSuperAdmin(UserAccessContext context) =>
        context.IsSystemOwner ||
        string.Equals(context.UserTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase);

    private static bool IsPanelRole(UserAccessContext context) =>
        context.IsSystemOwner ||
        string.Equals(context.UserTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(context.UserTypeCode, "ADMIN", StringComparison.OrdinalIgnoreCase);

    private sealed class ApplicationInfo
    {
        public long Id { get; init; }
        public string ClientId { get; init; } = string.Empty;
    }
}
