using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Enums;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Auth;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.MFA;
using Auth0rize.Infrastructure.Security;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Auth0rize.Application.Services;

public sealed class SetupService : ISetupService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenGenerationService _tokenGenerationService;
    private readonly ICryptoService _cryptoService;
    private readonly IMfaService _mfaService;
    private readonly IAuditService _auditService;
    private readonly Infrastructure.Email.IEmailService _emailService;
    private readonly Infrastructure.Email.IEmailConfigService _emailConfigService;
    private readonly IConfiguration _configuration;

    public SetupService(
        IPostgresConnectionFactory db,
        IPasswordHasher passwordHasher,
        ITokenGenerationService tokenGenerationService,
        ICryptoService cryptoService,
        IMfaService mfaService,
        IAuditService auditService,
        Infrastructure.Email.IEmailService emailService,
        Infrastructure.Email.IEmailConfigService emailConfigService,
        IConfiguration configuration)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenGenerationService = tokenGenerationService;
        _cryptoService = cryptoService;
        _mfaService = mfaService;
        _auditService = auditService;
        _emailService = emailService;
        _emailConfigService = emailConfigService;
        _configuration = configuration;
    }

    private bool IsSmtpConfigured() => _emailConfigService.IsConfigured();

    public async Task<SetupStatusResponse> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var smtpConfigured = IsSmtpConfigured();

        var hasActiveSuperadmin = await connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(
                SELECT 1 FROM security.user u
                JOIN security.usertype ut ON ut.id = u.usertypeid
                WHERE ut.code = 'SUPERADMIN' AND u.isactive = true AND u.isdeleted = false)");

        var hasPendingSuperadmin = hasActiveSuperadmin ? false : await connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(
                SELECT 1 FROM security.user u
                JOIN security.usertype ut ON ut.id = u.usertypeid
                WHERE ut.code = 'SUPERADMIN' AND u.isactive = false AND u.isdeleted = false)");

        var config = await connection.QuerySingleOrDefaultAsync("SELECT * FROM security.systemconfiguration WHERE id = 1");
        if (config is null)
        {
            return new SetupStatusResponse
            {
                IsInitialized = false,
                RequireOwnerMfa = false,
                RequireEmailConfirmation = true,
                HasActiveSuperadmin = hasActiveSuperadmin,
                HasPendingSuperadmin = hasPendingSuperadmin,
                SmtpConfigured = smtpConfigured,
                IsDemo = _configuration.GetValue<bool>("Demo:Enabled")
            };
        }

        return new SetupStatusResponse
        {
            IsInitialized = (bool)config.isinitialized,
            InitializationDate = config.initializationdate,
            SystemOwnerId = config.systemownerid,
            RequireOwnerMfa = (bool)config.requireownermfa,
            RequireEmailConfirmation = (bool)config.requireemailconfirmation,
            HasActiveSuperadmin = hasActiveSuperadmin,
            HasPendingSuperadmin = hasPendingSuperadmin,
            SmtpConfigured = smtpConfigured,
            IsDemo = _configuration.GetValue<bool>("Demo:Enabled")
        };
    }

    public async Task<SetupInitializeResponse> InitializeAsync(SetupInitializeRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await using var transaction = connection.BeginTransaction();

        long userId;
        var confirmationToken = (string?)null;
        var mfaSetupToken = (string?)null;
        var qrCodeUri = (string?)null;
        var requireEmailConfirmation = request.RequireEmailConfirmation && IsSmtpConfigured();

        try
        {
            var alreadyInit = await connection.ExecuteScalarAsync<bool>(
                "SELECT COALESCE(isinitialized, false) FROM security.systemconfiguration WHERE id = 1", transaction: transaction);
            if (alreadyInit) throw new ForbiddenException("System is already initialized.");

            var emailExists = await connection.ExecuteScalarAsync<bool>(
                "SELECT COUNT(*) FROM security.user WHERE LOWER(email) = LOWER(@Email)", new { Email = request.OwnerEmail }, transaction);
            if (emailExists) throw new ConflictException("User", $"Email '{request.OwnerEmail}' is already registered.");

            var userNameExists = await connection.ExecuteScalarAsync<bool>(
                "SELECT COUNT(*) FROM security.user WHERE LOWER(username) = LOWER(@Username)", new { Username = request.OwnerUserName }, transaction);
            if (userNameExists) throw new ConflictException("User", $"Username '{request.OwnerUserName}' is already taken.");

            var userTypeId = await connection.ExecuteScalarAsync<long>(
                "SELECT id FROM security.usertype WHERE code = 'SUPERADMIN'", transaction: transaction);

            var passwordHash = _passwordHasher.HashPassword(request.OwnerPassword);
            userId = await connection.ExecuteScalarAsync<long>(
                @"INSERT INTO security.user (email, username, passwordhash, firstname, lastname, usertypeid, isactive, isconfirmed, isdoublefactoractive, issystemowner, isdeleted)
                  VALUES (@Email, @UserName, @PasswordHash, @FirstName, @LastName, @UserTypeId, false, @IsConfirmed, false, true, false) RETURNING id",
                new { Email = request.OwnerEmail, UserName = request.OwnerUserName, PasswordHash = passwordHash, FirstName = request.OwnerFirstName, LastName = request.OwnerLastName, UserTypeId = userTypeId, IsConfirmed = !requireEmailConfirmation },
                transaction);

            await connection.ExecuteAsync(
                @"INSERT INTO security.systemconfiguration (id, isinitialized, initializationdate, systemownerid, requireownermfa, requireemailconfirmation)
                  VALUES (1, true, NOW(), @SystemOwnerId, @RequireOwnerMfa, @RequireEmailConfirmation)
                  ON CONFLICT (id) DO UPDATE SET isinitialized = true, initializationdate = NOW(), systemownerid = @SystemOwnerId, requireownermfa = @RequireOwnerMfa, requireemailconfirmation = @RequireEmailConfirmation",
                new { SystemOwnerId = userId, request.RequireOwnerMfa, RequireEmailConfirmation = requireEmailConfirmation },
                transaction);

            var existingDomainId = await connection.QuerySingleOrDefaultAsync<long?>(
                "SELECT id FROM security.domain WHERE LOWER(name) = 'default' AND isdeleted = false LIMIT 1",
                transaction: transaction);

            long defaultDomainId;
            if (existingDomainId.HasValue)
            {
                defaultDomainId = existingDomainId.Value;
            }
            else
            {
                defaultDomainId = await connection.ExecuteScalarAsync<long>(
                    @"INSERT INTO security.domain (name, description, isactive, isdeleted, userregistration)
                      VALUES ('Default', 'Default domain', true, false, @UserId) RETURNING id",
                    new { UserId = userId },
                    transaction);

                await connection.ExecuteAsync(
                    Infrastructure.Data.Queries.SsoPageQueries.CreateDefaultForDomain,
                    new { DomainId = defaultDomainId, UserRegistration = userId },
                    transaction);
                await connection.ExecuteAsync(
                    Infrastructure.Data.Queries.SsoTemplateQueries.CloneDefaultForDomain,
                    new { DomainId = defaultDomainId, UserRegistration = userId },
                    transaction);
            }

            var superadminRoleId = await connection.ExecuteScalarAsync<long>(
                "SELECT id FROM security.role WHERE code = 'SUPERADMIN'", transaction: transaction);

            await connection.ExecuteAsync(
                @"INSERT INTO security.userdomain (userid, domainid, roleid, isactive, isdeleted, userregistration)
                  VALUES (@UserId, @DomainId, @RoleId, true, false, @UserId)",
                new { UserId = userId, DomainId = defaultDomainId, RoleId = superadminRoleId },
                transaction);

            if (requireEmailConfirmation)
            {
                confirmationToken = _tokenGenerationService.GenerateSecurityToken();
                await connection.ExecuteAsync(
                    @"INSERT INTO security.securitytoken (id, userid, tokenhash, tokentype, expirationdate, attempts)
                      VALUES (@Id, @UserId, @TokenHash, 'EMAIL_CONFIRMATION', NOW() + INTERVAL '24 hours', 0)",
                    new { Id = Guid.NewGuid(), UserId = userId, TokenHash = _tokenGenerationService.HashToken(confirmationToken) },
                    transaction);
            }
            else if (request.RequireOwnerMfa)
            {
                (mfaSetupToken, qrCodeUri) = await CreateMfaSetupAsync(connection, transaction, userId, request.OwnerEmail);
            }
            else
            {
                await connection.ExecuteAsync(
                    "UPDATE security.user SET isactive = true WHERE id = @Id",
                    new { Id = userId },
                    transaction);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        if (confirmationToken is not null)
        {
            // El token es Base64 y puede contener '+' y '/'. Sin codificar, Angular
            // convierte '+' en espacio al leer el query param y el hash no coincide.
            var link = $"{GetFrontendBaseUrl()}/setup/verify?token={Uri.EscapeDataString(confirmationToken)}";
            var html = $@"
                <div style='font-family:Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;'>
                  <h2 style='color:#0f172a;'>Activa tu cuenta Auth0rize</h2>
                  <p style='color:#334155;'>Hola {request.OwnerFirstName}, tu cuenta de superadministrador fue creada. Confirma tu correo para continuar con el registro obligatorio de tu 2FA.</p>
                  <p style='text-align:center;margin:32px 0;'>
                    <a href='{link}' style='background:#0f172a;color:#ffffff;padding:12px 24px;border-radius:8px;text-decoration:none;font-weight:bold;'>Confirmar correo y activar 2FA</a>
                  </p>
                  <p style='color:#94a3b8;font-size:12px;'>Si el botón no funciona, copia y pega este enlace en tu navegador:<br/>{link}</p>
                  <p style='color:#94a3b8;font-size:12px;'>Este enlace expira en 24 horas.</p>
                </div>";
            try { await _emailService.SendAsync(request.OwnerEmail, "Confirma tu correo - Auth0rize", html, cancellationToken: cancellationToken); }
            catch { }
        }

        if (confirmationToken is not null)
        {
            return new SetupInitializeResponse
            {
                Message = "Usuario creado. Se envió un enlace de verificación a tu correo; confirma tu email y registra tu 2FA para activar la cuenta.",
                ConfirmationLink = $"{GetFrontendBaseUrl()}/setup/verify?token={Uri.EscapeDataString(confirmationToken)}",
                RequiresEmailConfirmation = true,
                MfaRequired = false
            };
        }

        if (mfaSetupToken is not null)
        {
            return new SetupInitializeResponse
            {
                Message = "Usuario creado. Registra tu 2FA para activar la cuenta.",
                RequiresEmailConfirmation = false,
                MfaRequired = true,
                MfaSetupToken = mfaSetupToken,
                QrCodeUri = qrCodeUri
            };
        }

        return new SetupInitializeResponse
        {
            Message = "Sistema inicializado. Ya puedes iniciar sesión.",
            RequiresEmailConfirmation = false,
            MfaRequired = false
        };
    }

    public async Task<SetupVerifyLinkResponse> VerifyLinkAsync(SetupVerifyLinkRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var tokenHash = _tokenGenerationService.HashToken(request.Token);
        var securityToken = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.securitytoken WHERE tokenhash = @TokenHash AND tokentype = 'EMAIL_CONFIRMATION' AND expirationdate > NOW() AND useddate IS NULL",
            new { TokenHash = tokenHash });
        if (securityToken is null) throw new UnauthorizedException("Invalid or expired confirmation link.");

        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE id = @Id AND isdeleted = false",
            new { Id = (long)securityToken.userid });
        if (user is null) throw new NotFoundException("User", (long)securityToken.userid);

        if ((bool)user.isactive)
            throw new ForbiddenException("Account is already active. Please sign in.");

        await connection.ExecuteAsync("UPDATE security.user SET isconfirmed = true WHERE id = @Id", new { Id = (long)user.id });
        await connection.ExecuteAsync("UPDATE security.securitytoken SET useddate = NOW() WHERE id = @Id", new { Id = securityToken.id });

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.EMAIL_CONFIRMED, success: true,
            userId: (long)user.id, cancellationToken: cancellationToken);

        var config = await connection.QuerySingleOrDefaultAsync(
            "SELECT requireownermfa FROM security.systemconfiguration WHERE id = 1");
        var requireOwnerMfa = config is null || (bool)config.requireownermfa;

        if (requireOwnerMfa && !(bool)user.isdoublefactoractive)
        {
            var (mfaSetupToken, qrCodeUri) = await CreateMfaSetupAsync(connection, null, (long)user.id, (string)user.email);
            return new SetupVerifyLinkResponse
            {
                Message = "Correo confirmado. Registra tu 2FA (obligatorio) para activar tu cuenta.",
                MfaRequired = true,
                Activated = false,
                MfaSetupToken = mfaSetupToken,
                QrCodeUri = qrCodeUri
            };
        }

        await connection.ExecuteAsync("UPDATE security.user SET isactive = true WHERE id = @Id", new { Id = (long)user.id });
        return new SetupVerifyLinkResponse
        {
            Message = "Correo confirmado y cuenta activada. Ya puedes iniciar sesión.",
            MfaRequired = false,
            Activated = true
        };
    }

    public async Task ConfirmMfaAsync(SetupConfirmMfaRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var tokenHash = _tokenGenerationService.HashToken(request.MfaSetupToken);
        var securityToken = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.securitytoken WHERE tokenhash = @TokenHash AND tokentype = 'MFA_SETUP' AND expirationdate > NOW() AND useddate IS NULL",
            new { TokenHash = tokenHash });
        if (securityToken is null) throw new UnauthorizedException("Invalid or expired setup link.");

        if ((short)securityToken.attempts >= 5)
            throw new UnauthorizedException("Too many failed attempts. Restart the onboarding process.");

        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE id = @Id AND isdeleted = false",
            new { Id = (long)securityToken.userid });
        if (user is null) throw new NotFoundException("User", (long)securityToken.userid);

        if ((bool)user.isactive)
            throw new ForbiddenException("Account is already active. Please sign in.");

        var mfa = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.usermfa WHERE userid = @UserId AND isactive = true",
            new { UserId = (long)user.id });
        if (mfa is null) throw new NotFoundException("MFA Configuration", (long)user.id);

        var secret = _cryptoService.Decrypt((string)mfa.secretencrypted);
        if (!_mfaService.ValidateCode(secret, request.Code.Trim()))
        {
            await connection.ExecuteAsync(
                "UPDATE security.securitytoken SET attempts = attempts + 1 WHERE id = @Id",
                new { Id = securityToken.id });
            throw new ValidationException("Code", "Invalid MFA code.");
        }

        await using var transaction = connection.BeginTransaction();
        try
        {
            await connection.ExecuteAsync(
                "UPDATE security.usermfa SET isverified = true WHERE id = @Id",
                new { Id = mfa.id },
                transaction);
            await connection.ExecuteAsync(
                "UPDATE security.user SET isdoublefactoractive = true, isactive = true WHERE id = @Id",
                new { Id = (long)user.id },
                transaction);
            await connection.ExecuteAsync(
                "UPDATE security.securitytoken SET useddate = NOW() WHERE id = @Id",
                new { Id = securityToken.id },
                transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.MFA_CHALLENGE_VERIFIED, success: true,
            userId: (long)user.id, cancellationToken: cancellationToken);
    }

    private async Task<(string SetupToken, string QrCodeUri)> CreateMfaSetupAsync(
        System.Data.IDbConnection connection, System.Data.IDbTransaction? transaction, long userId, string email)
    {
        var issuer = _configuration["Mfa:Issuer"] ?? "Auth0rize SSO";
        var secret = _mfaService.GenerateSecret();
        var qrCodeUri = _mfaService.GetQrCodeUri(secret, email, issuer);
        var encryptedSecret = _cryptoService.Encrypt(secret);

        await connection.ExecuteAsync(
            @"INSERT INTO security.usermfa (userid, mfatype, secretencrypted, isactive, isverified)
              VALUES (@UserId, 'TOTP', @SecretEncrypted, true, false)
              ON CONFLICT (userid, mfatype) DO UPDATE SET secretencrypted = @SecretEncrypted, isactive = true, isverified = false",
            new { UserId = userId, SecretEncrypted = encryptedSecret },
            transaction);

        var setupToken = _tokenGenerationService.GenerateSecurityToken();
        await connection.ExecuteAsync(
            @"INSERT INTO security.securitytoken (id, userid, tokenhash, tokentype, expirationdate, attempts)
              VALUES (@Id, @UserId, @TokenHash, 'MFA_SETUP', NOW() + INTERVAL '1 hour', 0)",
            new { Id = Guid.NewGuid(), UserId = userId, TokenHash = _tokenGenerationService.HashToken(setupToken) },
            transaction);

        return (setupToken, qrCodeUri);
    }

    private string GetFrontendBaseUrl() =>
        _configuration["Frontend:BaseUrl"] ?? "http://localhost:4200";
}
