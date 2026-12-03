using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Security;
using Dapper;
using Npgsql;

namespace Auth0rize.Application.Services;

/// <summary>
/// Crea datos de demostración para que una instalación de demo se pueda usar
/// sin ejecutar el asistente de configuración inicial:
///
///   admin        / Admin123!  -> SUPERADMIN (propietario del sistema)
///   admin.portal / Admin123!  -> ADMIN, administrador de "Portal Clientes"
///   user.portal  / User123!   -> USER, solo puede autenticarse en "Portal Clientes"
///
/// Solo se ejecuta cuando Demo:Enabled = true. Es idempotente: se puede llamar
/// en cada arranque y siempre deja las cuentas demo activas y con su contraseña
/// conocida.
/// </summary>
public sealed class DemoDataSeeder(
    IPostgresConnectionFactory db,
    IPasswordHasher passwordHasher,
    ISetupService setupService)
{
    public const string OwnerUserName = "admin";
    public const string OwnerEmail = "admin@demo.auth0rize.com";
    public const string OwnerPassword = "Admin123!";

    public const string AppAdminUserName = "admin.portal";
    public const string AppAdminEmail = "admin.portal@demo.auth0rize.com";
    public const string AppAdminPassword = "Admin123!";

    public const string PortalUserName = "user.portal";
    public const string PortalUserEmail = "user.portal@demo.auth0rize.com";
    public const string PortalUserPassword = "User123!";

    public const string PortalClientId = "portal-clientes";

    /// <summary>
    /// Redirect URI del portal desplegado en Render (rama render-demo). Sin ella el
    /// flujo OAuth de "Portal Clientes" responde redirect_uri_mismatch.
    /// </summary>
    public const string PortalRedirectUri = "https://auth0rize-app.onrender.com";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        using var connection = db.CreateConnection();

        var initialized = await connection.ExecuteScalarAsync<bool>(
            "SELECT COALESCE((SELECT IsInitialized FROM security.SystemConfiguration WHERE Id = 1), FALSE)");

        if (!initialized)
        {
            try
            {
                await setupService.InitializeAsync(new SetupInitializeRequest
                {
                    OwnerEmail = OwnerEmail,
                    OwnerUserName = OwnerUserName,
                    OwnerPassword = OwnerPassword,
                    OwnerConfirmPassword = OwnerPassword,
                    OwnerFirstName = "Demo",
                    OwnerLastName = "Superadmin",
                    RequireOwnerMfa = false,
                    RequireEmailConfirmation = false
                }, cancellationToken);
            }
            catch (ForbiddenException)
            {
                // Otra instancia ya inicializó el sistema; continuamos.
            }
        }

        await connection.ExecuteAsync(
            @"INSERT INTO application.Application (Name, Description, ClientId, IsConfidential, IsActive)
              VALUES ('Portal Clientes', 'Aplicación de demostración para usuarios finales.', @ClientId, FALSE, TRUE)
              ON CONFLICT (ClientId) DO NOTHING",
            new { ClientId = PortalClientId });

        await connection.ExecuteAsync(
            @"INSERT INTO application.ApplicationRedirectUri (ApplicationId, RedirectUri, IsActive)
              SELECT Id, @RedirectUri, TRUE
              FROM application.Application
              WHERE ClientId = @ClientId
              ON CONFLICT (ApplicationId, RedirectUri) DO NOTHING",
            new { ClientId = PortalClientId, RedirectUri = PortalRedirectUri });

        var dashboardAppId = await connection.ExecuteScalarAsync<long>(
            "SELECT Id FROM application.Application WHERE ClientId = 'auth0rize-dashboard'");
        var portalAppId = await connection.ExecuteScalarAsync<long>(
            "SELECT Id FROM application.Application WHERE ClientId = @ClientId",
            new { ClientId = PortalClientId });
        var appAdminRoleId = await connection.ExecuteScalarAsync<short?>(
            "SELECT Id FROM security.Role WHERE Code = 'APPLICATION_ADMIN'");

        var ownerId = await connection.ExecuteScalarAsync<long>(
            @"SELECT Id FROM security.""user"" WHERE LOWER(UserName) = LOWER(@UserName) AND IsDeleted = FALSE",
            new { UserName = OwnerUserName });

        // Repartir el alta del propietario en el tiempo para que la gráfica de
        // usuarios por mes no quede concentrada en un solo mes.
        await connection.ExecuteAsync(
            @"UPDATE security.""user"" SET RegistrationDate = NOW() - INTERVAL '6 months' WHERE Id = @Id",
            new { Id = ownerId });

        var appAdminId = await EnsureUserAsync(
            connection, AppAdminUserName, AppAdminEmail, AppAdminPassword,
            "Demo", "Administrador de Portal", "ADMIN", 3, cancellationToken);

        var portalUserId = await EnsureUserAsync(
            connection, PortalUserName, PortalUserEmail, PortalUserPassword,
            "Demo", "Usuario de Portal", "USER", 1, cancellationToken);

        await GrantApplicationAsync(connection, ownerId, dashboardAppId, null);
        await GrantApplicationAsync(connection, appAdminId, dashboardAppId, null);
        await GrantApplicationAsync(connection, appAdminId, portalAppId, appAdminRoleId);
        await GrantApplicationAsync(connection, portalUserId, portalAppId, null);

        await SeedAuthenticationActivityAsync(
            connection, ownerId, appAdminId, portalUserId, dashboardAppId, portalAppId, cancellationToken);
    }

    private static async Task SeedAuthenticationActivityAsync(
        NpgsqlConnection connection,
        long ownerId,
        long appAdminId,
        long portalUserId,
        long dashboardAppId,
        long portalAppId,
        CancellationToken cancellationToken)
    {
        // Idempotente: no duplicar si ya se sembraron eventos de demo.
        var existing = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM history.AuthenticationEvent WHERE UserAgent = 'DemoSeeder'");
        if (existing > 0) return;

        var users = new[] { ownerId, appAdminId, portalUserId };
        var apps = new[] { dashboardAppId, portalAppId };
        var rnd = new Random(42);

        // Eventos repartidos en los últimos 7 días para llenar la gráfica diaria.
        var inserts = new List<(long UserId, long ApplicationId, string EventType, bool Success, int DaysAgo)>();
        for (var d = 0; d < 7; d++)
        {
            foreach (var u in users)
            {
                foreach (var a in apps)
                {
                    var n = rnd.Next(2, 6);
                    for (var i = 0; i < n; i++)
                        inserts.Add((u, a, "LOGIN_SUCCESS", true, d));
                }
            }
            if (d % 2 == 0)
                inserts.Add((portalUserId, portalAppId, "LOGIN_FAILED", false, d));
            if (d % 3 == 0)
                inserts.Add((appAdminId, dashboardAppId, "MFA_CHALLENGE_SENT", true, d));
        }

        // Eventos mensuales para los últimos 6 meses (gráfica mensual y altas de usuarios).
        for (var m = 1; m <= 6; m++)
        {
            foreach (var u in users)
                inserts.Add((u, dashboardAppId, "LOGIN_SUCCESS", true, m * 30));
            if (m % 2 == 0)
                inserts.Add((portalUserId, portalAppId, "TOKEN_REFRESHED", true, m * 30));
        }

        foreach (var e in inserts)
        {
            await connection.ExecuteAsync(
                @"INSERT INTO history.AuthenticationEvent
                    (UserId, ApplicationId, EventType, Success, IpAddress, UserAgent, RegistrationDate)
                  VALUES
                    (@UserId, @ApplicationId, @EventType, @Success, '127.0.0.1', 'DemoSeeder',
                     NOW() - (@DaysAgo::text || ' days')::interval)",
                new
                {
                    UserId = e.UserId,
                    ApplicationId = e.ApplicationId,
                    EventType = e.EventType,
                    Success = e.Success,
                    DaysAgo = e.DaysAgo
                });
        }
    }

    private async Task<long> EnsureUserAsync(
        NpgsqlConnection connection,
        string userName,
        string email,
        string password,
        string firstName,
        string lastName,
        string userTypeCode,
        int registrationMonthsAgo = 0,
        CancellationToken cancellationToken = default)
    {
        var userTypeId = await connection.ExecuteScalarAsync<short>(
            "SELECT Id FROM security.UserType WHERE Code = @Code",
            new { Code = userTypeCode });

        var passwordHash = passwordHasher.HashPassword(password);

        var existingId = await connection.ExecuteScalarAsync<long?>(
            @"SELECT Id FROM security.""user"" WHERE LOWER(UserName) = LOWER(@UserName) AND IsDeleted = FALSE",
            new { UserName = userName });

        if (existingId.HasValue)
        {
            await connection.ExecuteAsync(
                @"UPDATE security.""user""
                  SET Email = @Email,
                      PasswordHash = @PasswordHash,
                      FirstName = @FirstName,
                      LastName = @LastName,
                      UserTypeId = @UserTypeId,
                      IsActive = TRUE,
                      IsConfirmed = TRUE,
                      IsDoubleFactorActive = FALSE,
                      IsDeleted = FALSE,
                      DateUpdate = NOW()
                  WHERE Id = @Id",
                new
                {
                    Id = existingId.Value,
                    Email = email,
                    PasswordHash = passwordHash,
                    FirstName = firstName,
                    LastName = lastName,
                    UserTypeId = userTypeId
                });

            return existingId.Value;
        }

        return await connection.ExecuteScalarAsync<long>(
            @"INSERT INTO security.""user""
                (Email, UserName, PasswordHash, FirstName, LastName, UserTypeId,
                 IsActive, IsConfirmed, IsDoubleFactorActive, IsSystemOwner, IsDeleted,
                 RegistrationDate)
              VALUES (@Email, @UserName, @PasswordHash, @FirstName, @LastName, @UserTypeId,
                      TRUE, TRUE, FALSE, FALSE, FALSE,
                      NOW() - (@MonthsAgo::text || ' months')::interval)
              RETURNING Id",
            new
            {
                Email = email,
                UserName = userName,
                PasswordHash = passwordHash,
                FirstName = firstName,
                LastName = lastName,
                UserTypeId = userTypeId,
                MonthsAgo = registrationMonthsAgo
            });
    }

    private static Task GrantApplicationAsync(
        NpgsqlConnection connection,
        long userId,
        long applicationId,
        short? roleId) =>
        connection.ExecuteAsync(
            @"INSERT INTO security.UserApplication (UserId, ApplicationId, IsActive, AccessLevel, RoleId, IsDeleted)
              VALUES (@UserId, @ApplicationId, TRUE, 'FULL', @RoleId, FALSE)
              ON CONFLICT (UserId, ApplicationId) DO UPDATE
              SET IsActive = TRUE,
                  IsDeleted = FALSE,
                  RoleId = EXCLUDED.RoleId,
                  DateUpdate = NOW()",
            new { UserId = userId, ApplicationId = applicationId, RoleId = roleId });
}
