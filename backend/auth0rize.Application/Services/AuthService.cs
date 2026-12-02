using System.Security.Claims;
using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Security;
using Auth0rize.Domain.Enums;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Auth;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.MFA;
using Auth0rize.Infrastructure.Security;
using Microsoft.Extensions.Logging;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ITokenGenerationService _tokenGenerationService;
    private readonly IMfaService _mfaService;
    private readonly IMfaChallengeService _mfaChallengeService;
    private readonly ICryptoService _cryptoService;
    private readonly IAuditService _auditService;
    private readonly IApplicationAccessService _applicationAccess;
    private readonly Infrastructure.Email.IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IPostgresConnectionFactory db,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        ITokenGenerationService tokenGenerationService,
        IMfaService mfaService,
        IMfaChallengeService mfaChallengeService,
        ICryptoService cryptoService,
        IAuditService auditService,
        IApplicationAccessService applicationAccess,
        Infrastructure.Email.IEmailService emailService,
        ILogger<AuthService> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _tokenGenerationService = tokenGenerationService;
        _mfaService = mfaService;
        _mfaChallengeService = mfaChallengeService;
        _cryptoService = cryptoService;
        _auditService = auditService;
        _applicationAccess = applicationAccess;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<bool> IdentifyUserAsync(string emailOrUserName, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        return await connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(
                SELECT 1 FROM security.user
                WHERE (LOWER(email) = LOWER(@Value) OR LOWER(username) = LOWER(@Value))
                  AND isdeleted = false)",
            new { Value = emailOrUserName });
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var app = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM application.application WHERE clientid = @ClientId AND isactive = true AND isdeleted = false",
            new { request.ClientId });
        var applicationId = app is null ? (long?)null : (long)app.id;

        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE (LOWER(email) = LOWER(@EmailOrUserName) OR LOWER(username) = LOWER(@EmailOrUserName)) AND isdeleted = false",
            new { request.EmailOrUserName });

        if (user is null)
        {
            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.LOGIN_FAILED, success: false, applicationId: applicationId,
                ipAddress: request.IpAddress, userAgent: request.UserAgent,
                failureReason: "Invalid credentials", cancellationToken: cancellationToken);
            throw new UnauthorizedException("Invalid email/username or password.");
        }

        if (!(bool)user.isactive)
            throw new UnauthorizedException("Account is disabled.");

        if (!(bool)user.isconfirmed)
            throw new UnauthorizedException("Email not confirmed.");

        if (!_passwordHasher.VerifyPassword(request.Password, (string)user.passwordhash))
        {
            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.LOGIN_FAILED, success: false, userId: (long)user.id,
                applicationId: applicationId,
                ipAddress: request.IpAddress, userAgent: request.UserAgent,
                failureReason: "Invalid password", cancellationToken: cancellationToken);
            throw new UnauthorizedException("Invalid email/username or password.");
        }

        try
        {
            await _applicationAccess.EnsureCanAuthenticateAsync((long)user.id, request.ClientId, cancellationToken);
        }
        catch (ForbiddenException ex)
        {
            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.LOGIN_FAILED, success: false, userId: (long)user.id,
                applicationId: applicationId,
                ipAddress: request.IpAddress, userAgent: request.UserAgent,
                failureReason: ex.Message, cancellationToken: cancellationToken);
            throw;
        }

        if ((bool)user.isdoublefactoractive)
        {
            var mfaRecord = await connection.QuerySingleOrDefaultAsync(
                "SELECT * FROM security.usermfa WHERE userid = @UserId AND isactive = true",
                new { UserId = (long)user.id });

            if (mfaRecord is not null)
            {
                var challengeId = await _mfaChallengeService.CreateChallengeAsync(
                    (long)user.id, (long)mfaRecord.id, TimeSpan.FromMinutes(5), cancellationToken);

                await _auditService.LogAuthenticationEventAsync(
                    AuthenticationEventType.MFA_CHALLENGE_SENT, success: true, userId: (long)user.id,
                    applicationId: applicationId,
                    ipAddress: request.IpAddress, userAgent: request.UserAgent,
                    cancellationToken: cancellationToken);

                return new LoginResponse
                {
                    UserId = (long)user.id, Email = (string)user.email, UserName = (string)user.username,
                    FirstName = (string)user.firstname, LastName = (string)user.lastname,
                    IsConfirmed = (bool)user.isconfirmed, IsMfaActive = true,
                    MfaChallengeId = challengeId, RequiresMfa = true
                };
            }
        }

        return await CompleteLoginAsync(user, request.ClientId, request.IpAddress, request.UserAgent, cancellationToken);
    }

    public async Task<LoginResponse> LoginMfaAsync(LoginMfaRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var app = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM application.application WHERE clientid = @ClientId AND isactive = true AND isdeleted = false",
            new { request.ClientId });
        var applicationId = app is null ? (long?)null : (long)app.id;

        var challenge = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.mfachallenge WHERE id = @Id", new { Id = request.ChallengeId });
        if (challenge is null) throw new NotFoundException("MFA Challenge", request.ChallengeId);
        if (challenge.useddate is not null) throw new UnauthorizedException("MFA challenge already used.");
        if ((DateTime)challenge.expirationdate < DateTime.UtcNow) throw new UnauthorizedException("MFA challenge expired.");

        const int maxAttempts = 5;
        if ((short)challenge.attempts >= maxAttempts)
        {
            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.ACCOUNT_LOCKED, success: false, userId: (long)challenge.userid,
                applicationId: applicationId,
                ipAddress: request.IpAddress, userAgent: request.UserAgent,
                failureReason: "MFA lockout", cancellationToken: cancellationToken);
            throw new UnauthorizedException("Too many failed attempts. Account locked.");
        }

        var mfa = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.usermfa WHERE id = @Id AND userid = @UserId AND isactive = true",
            new { Id = (long)challenge.usermfaid, UserId = (long)challenge.userid });
        if (mfa is null) throw new UnauthorizedException("MFA configuration not found.");

        var secret = _cryptoService.Decrypt((string)mfa.secretencrypted);
        var isValid = _mfaService.ValidateCode(secret, request.Code.Trim());

        if (!isValid)
        {
            await connection.ExecuteAsync(
                "UPDATE security.mfachallenge SET attempts = attempts + 1 WHERE id = @Id",
                new { Id = request.ChallengeId });

            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.MFA_CHALLENGE_FAILED, success: false, userId: (long)challenge.userid,
                applicationId: applicationId,
                ipAddress: request.IpAddress, userAgent: request.UserAgent,
                failureReason: "Invalid MFA code", cancellationToken: cancellationToken);

            throw new UnauthorizedException("Invalid MFA code.");
        }

        await connection.ExecuteAsync(
            "UPDATE security.mfachallenge SET useddate = NOW() WHERE id = @Id",
            new { Id = request.ChallengeId });

        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE id = @Id", new { Id = (long)challenge.userid });
        if (user is null) throw new NotFoundException("User", (long)challenge.userid);
        if (!(bool)user.isactive) throw new UnauthorizedException("Account is disabled.");
        if (!(bool)user.isconfirmed) throw new UnauthorizedException("Email not confirmed.");

        try
        {
            await _applicationAccess.EnsureCanAuthenticateAsync((long)user.id, request.ClientId, cancellationToken);
        }
        catch (ForbiddenException ex)
        {
            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.LOGIN_FAILED, success: false, userId: (long)user.id,
                applicationId: applicationId,
                ipAddress: request.IpAddress, userAgent: request.UserAgent,
                failureReason: ex.Message, cancellationToken: cancellationToken);
            throw;
        }

        return await CompleteLoginAsync(user, request.ClientId, request.IpAddress, request.UserAgent, cancellationToken);
    }

    public async Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var emailExists = await connection.ExecuteScalarAsync<bool>(
            "SELECT COUNT(*) FROM security.user WHERE LOWER(email) = LOWER(@Email)", new { request.Email });
        if (emailExists) throw new ConflictException("User", $"Email '{request.Email}' is already registered.");

        var userNameExists = await connection.ExecuteScalarAsync<bool>(
            "SELECT COUNT(*) FROM security.user WHERE LOWER(username) = LOWER(@UserName)", new { request.UserName });
        if (userNameExists) throw new ConflictException("User", $"Username '{request.UserName}' is already taken.");

        var passwordHash = _passwordHasher.HashPassword(request.Password);

        var userId = await connection.ExecuteScalarAsync<long>(
            @"INSERT INTO security.user (email, username, passwordhash, firstname, lastname, usertypeid, isactive, isconfirmed, isdoublefactoractive, issystemowner, isdeleted)
              VALUES (@Email, @UserName, @PasswordHash, @FirstName, @LastName, 2, true, false, false, false, false)
              RETURNING id",
            new { request.Email, request.UserName, PasswordHash = passwordHash, request.FirstName, request.LastName });

        var confirmationToken = _tokenGenerationService.GenerateSecurityToken();
        var tokenHash = _tokenGenerationService.HashToken(confirmationToken);

        await connection.ExecuteAsync(
            @"INSERT INTO security.securitytoken (id, userid, tokenhash, tokentype, expirationdate, attempts)
              VALUES (@Id, @UserId, @TokenHash, 'EMAIL_CONFIRMATION', NOW() + INTERVAL '24 hours', 0)",
            new { Id = Guid.NewGuid(), UserId = userId, TokenHash = tokenHash });

        try
        {
            await _emailService.SendAsync(
                request.Email, "Confirm your email",
                $"<p>Please confirm your email by clicking <a href='{request.ClientId}/confirm-email?token={Uri.EscapeDataString(confirmationToken)}'>here</a>.</p>",
                cancellationToken: cancellationToken);
        }
        catch { }

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.LOGIN_SUCCESS, success: true, userId: userId,
            ipAddress: request.IpAddress, userAgent: request.UserAgent,
            cancellationToken: cancellationToken);

        return new LoginResponse
        {
            UserId = userId, Email = request.Email, UserName = request.UserName,
            FirstName = request.FirstName, LastName = request.LastName,
            IsConfirmed = false, RequiresMfa = false
        };
    }

    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var tokenHash = _tokenGenerationService.HashToken(request.Token);
        var securityToken = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.securitytoken WHERE tokenhash = @TokenHash AND tokentype = 'EMAIL_CONFIRMATION' AND expirationdate > NOW() AND useddate IS NULL",
            new { TokenHash = tokenHash });
        if (securityToken is null) throw new UnauthorizedException("Invalid or expired confirmation token.");

        await connection.ExecuteAsync("UPDATE security.user SET isconfirmed = true WHERE id = @UserId", new { UserId = (long)securityToken.userid });
        await connection.ExecuteAsync("UPDATE security.securitytoken SET useddate = NOW() WHERE id = @Id", new { securityToken.id });

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.EMAIL_CONFIRMED, success: true,
            userId: (long)securityToken.userid, cancellationToken: cancellationToken);
    }

    public async Task ResendConfirmationAsync(ResendConfirmationRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE LOWER(email) = LOWER(@Email) AND isconfirmed = false AND isdeleted = false",
            new { request.Email });
        if (user is null) return;

        var token = _tokenGenerationService.GenerateSecurityToken();
        var tokenHash = _tokenGenerationService.HashToken(token);

        await connection.ExecuteAsync(
            "DELETE FROM security.securitytoken WHERE userid = @UserId AND tokentype = 'EMAIL_CONFIRMATION'",
            new { UserId = (long)user.id });

        await connection.ExecuteAsync(
            @"INSERT INTO security.securitytoken (id, userid, tokenhash, tokentype, expirationdate, attempts)
              VALUES (@Id, @UserId, @TokenHash, 'EMAIL_CONFIRMATION', NOW() + INTERVAL '24 hours', 0)",
            new { Id = Guid.NewGuid(), UserId = (long)user.id, TokenHash = tokenHash });

        try { await _emailService.SendAsync(request.Email, "Confirm your email", $"<p>Your confirmation token: {token}</p>", cancellationToken: cancellationToken); }
        catch { }
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE LOWER(email) = LOWER(@Email) AND isactive = true AND isdeleted = false",
            new { request.Email });
        if (user is null) return;

        var token = _tokenGenerationService.GenerateSecurityToken();
        var tokenHash = _tokenGenerationService.HashToken(token);

        await connection.ExecuteAsync(
            "DELETE FROM security.securitytoken WHERE userid = @UserId AND tokentype = 'PASSWORD_RESET'",
            new { UserId = (long)user.id });

        await connection.ExecuteAsync(
            @"INSERT INTO security.securitytoken (id, userid, tokenhash, tokentype, expirationdate, attempts)
              VALUES (@Id, @UserId, @TokenHash, 'PASSWORD_RESET', NOW() + INTERVAL '1 hour', 0)",
            new { Id = Guid.NewGuid(), UserId = (long)user.id, TokenHash = tokenHash });

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.PASSWORD_RESET_REQUESTED, success: true,
            userId: (long)user.id, cancellationToken: cancellationToken);

        try { await _emailService.SendAsync(request.Email, "Reset your password", $"<p>Your reset token: {token}</p>", cancellationToken: cancellationToken); }
        catch { }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var tokenHash = _tokenGenerationService.HashToken(request.Token);
        var securityToken = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.securitytoken WHERE tokenhash = @TokenHash AND tokentype = 'PASSWORD_RESET' AND expirationdate > NOW() AND useddate IS NULL",
            new { TokenHash = tokenHash });
        if (securityToken is null) throw new UnauthorizedException("Invalid or expired reset token.");

        var passwordHash = _passwordHasher.HashPassword(request.NewPassword);
        await connection.ExecuteAsync("UPDATE security.user SET passwordhash = @PasswordHash WHERE id = @UserId",
            new { UserId = (long)securityToken.userid, PasswordHash = passwordHash });
        await connection.ExecuteAsync("UPDATE security.securitytoken SET useddate = NOW() WHERE id = @Id", new { securityToken.id });

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.PASSWORD_RESET_COMPLETED, success: true,
            userId: (long)securityToken.userid, cancellationToken: cancellationToken);
    }

    public async Task ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE id = @Id", new { Id = userId });
        if (user is null) throw new NotFoundException("User", userId);

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, (string)user.passwordhash))
            throw new UnauthorizedException("Current password is incorrect.");

        var passwordHash = _passwordHasher.HashPassword(request.NewPassword);
        await connection.ExecuteAsync("UPDATE security.user SET passwordhash = @PasswordHash WHERE id = @Id",
            new { Id = userId, PasswordHash = passwordHash });

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.PASSWORD_CHANGED, success: true,
            userId: userId, cancellationToken: cancellationToken);
    }

    public async Task LogoutAsync(long userId, Guid sessionId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("UPDATE security.usersession SET isactive = false, revokeddate = NOW() WHERE id = @Id", new { Id = sessionId });
        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.LOGOUT, success: true, userId: userId,
            ipAddress: ipAddress, userAgent: userAgent, cancellationToken: cancellationToken);
    }

    public async Task LogoutAllAsync(long userId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("UPDATE security.usersession SET isactive = false, revokeddate = NOW() WHERE userid = @UserId AND isactive = true", new { UserId = userId });
        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.LOGOUT, success: true, userId: userId,
            ipAddress: ipAddress, userAgent: userAgent, cancellationToken: cancellationToken);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, string clientId, string? clientSecret = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var tokenHash = _tokenGenerationService.HashToken(refreshToken);
        var existingToken = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM application.refreshtoken WHERE tokenhash = @TokenHash AND revokeddate IS NULL AND expirationdate > NOW()",
            new { TokenHash = tokenHash });
        if (existingToken is null) throw new UnauthorizedException("Invalid refresh token.");

        var user = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM security.user WHERE id = @Id AND isactive = true AND isdeleted = false",
            new { Id = (long)existingToken.userid });
        if (user is null) throw new UnauthorizedException("User is not active.");

        var app = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM application.application WHERE id = @ApplicationId AND clientid = @ClientId AND isactive = true AND isdeleted = false",
            new { ApplicationId = (long)existingToken.applicationid, ClientId = clientId });
        if (app is null)
            throw new UnauthorizedException("The refresh token does not belong to this application.");

        await _applicationAccess.EnsureCanAuthenticateAsync((long)user.id, clientId, cancellationToken);

        var newRefreshToken = _tokenGenerationService.GenerateRefreshToken();
        var newRefreshTokenHash = _tokenGenerationService.HashToken(newRefreshToken);

        await connection.ExecuteAsync("UPDATE application.refreshtoken SET revokeddate = NOW() WHERE id = @Id", new { id = (Guid)existingToken.id });
        await connection.ExecuteAsync(
            @"INSERT INTO application.refreshtoken (id, tokenhash, userid, applicationid, sessionid, scope, expirationdate)
              VALUES (@Id, @TokenHash, @UserId, @ApplicationId, @SessionId, @Scope, NOW() + INTERVAL '30 days')",
            new { Id = Guid.NewGuid(), TokenHash = newRefreshTokenHash, UserId = (long)existingToken.userid,
                  ApplicationId = (long)existingToken.applicationid, SessionId = (Guid)existingToken.sessionid,
                  Scope = (string)existingToken.scope });

        var userIdStr = ((long)user.id).ToString();
        var userTypeCode = await connection.ExecuteScalarAsync<string?>(
            "SELECT code FROM security.usertype WHERE id = @Id", new { Id = (short)user.usertypeid }) ?? "USER";
        var isSuperAdmin = (bool)user.issystemowner ||
            string.Equals(userTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase);
        var hasPanelAccess = isSuperAdmin ||
            string.Equals(userTypeCode, "ADMIN", StringComparison.OrdinalIgnoreCase);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userIdStr),
            new("sub", userIdStr),
            new(ClaimTypes.Email, (string)user.email),
            new("user_type_id", ((short)user.usertypeid).ToString()),
            new("user_type", userTypeCode),
            new("is_system_owner", ((bool)user.issystemowner).ToString().ToLowerInvariant()),
            new("panel_access", hasPanelAccess.ToString().ToLowerInvariant()),
            new("client_id", clientId)
        };

        var databasePermissions = await connection.QueryAsync<string>(
            isSuperAdmin
                ? "SELECT code FROM security.permission WHERE isactive = true"
                : @"SELECT DISTINCT p.code
                    FROM security.rolepermission rp
                    INNER JOIN security.permission p ON p.id = rp.permissionid
                    INNER JOIN (
                        SELECT ud.roleid
                        FROM security.userdomain ud
                        WHERE ud.userid = @UserId AND ud.isactive = true AND ud.isdeleted = false
                        UNION
                        SELECT ua.roleid
                        FROM security.userapplication ua
                        WHERE ua.userid = @UserId AND ua.isactive = true AND ua.isdeleted = false
                          AND ua.roleid IS NOT NULL
                    ) r ON r.roleid = rp.roleid
                    WHERE p.isactive = true",
            new { UserId = (long)user.id });

        if (isSuperAdmin)
        {
            foreach (var claim in new[]
            {
                "users.read", "users.create", "users.update", "users.delete",
                "domains.read", "domains.create", "domains.update", "domains.delete",
                "companies.read", "companies.create", "companies.update", "companies.delete",
                "applications.read", "applications.create", "applications.update", "applications.delete",
                "roles.read", "roles.create", "roles.update", "roles.delete",
                "permissions.read",
                "administrators.read", "administrators.create", "administrators.update", "administrators.delete",
                "transfers.read", "transfers.create", "transfers.accept", "transfers.reject", "transfers.cancel",
                "mfa.manage", "sso.read", "sso.update", "audit.read", "setup.manage", "admin.panel"
            })
            {
                claims.Add(new Claim("permission", claim));
            }
        }
        else
        {
            var policyCodes = databasePermissions
                .Select(PermissionCatalog.ToPolicyCode)
                .Where(code => code is not null)
                .Select(code => code!)
                .Distinct(StringComparer.Ordinal);

            foreach (var policyCode in policyCodes)
                claims.Add(new Claim("permission", policyCode));
        }

        var accessToken = _jwtTokenService.GenerateAccessToken(claims);

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.TOKEN_REFRESHED, success: true, userId: (long)user.id,
            cancellationToken: cancellationToken);

        return new AuthResponse { AccessToken = accessToken, RefreshToken = newRefreshToken, ExpiresIn = 3600, TokenType = "Bearer" };
    }

    public async Task RevokeTokenAsync(string token, string clientId, string? clientSecret = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var tokenHash = _tokenGenerationService.HashToken(token);
        await connection.ExecuteAsync("UPDATE application.refreshtoken SET revokeddate = NOW() WHERE tokenhash = @TokenHash", new { TokenHash = tokenHash });
    }

    public async Task<TokenIntrospectResponse> IntrospectTokenAsync(string token, string clientId, CancellationToken cancellationToken = default)
    {
        var principal = _jwtTokenService.ValidateToken(token);
        if (principal is null) return new TokenIntrospectResponse { Active = false };

        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var exp = principal.FindFirst("exp")?.Value;

        return new TokenIntrospectResponse
        {
            Active = true, Sub = userId, ClientId = clientId, TokenType = "Bearer",
            Exp = exp is not null ? long.Parse(exp) : null
        };
    }

    public async Task<IReadOnlyList<SessionResponse>> GetActiveSessionsAsync(long userId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var sessions = await connection.QueryAsync(
            "SELECT id, userid, applicationid, sessiontokenhash, refreshtokenhash, ipaddress, useragent, createddate, lastactivitydate, expirationdate, isactive FROM security.usersession WHERE userid = @UserId AND isactive = true ORDER BY lastactivitydate DESC",
            new { UserId = userId });

        return sessions.Select(s => new SessionResponse
        {
            Id = (Guid)((dynamic)s).id, ApplicationId = (long)((dynamic)s).applicationid,
            IpAddress = (string?)((dynamic)s).ipaddress ?? "", UserAgent = (string?)((dynamic)s).useragent ?? "",
            CreatedDate = (DateTime)((dynamic)s).createddate,
            LastActivityDate = ((dynamic)s).lastactivitydate is DateTime dt ? dt : DateTime.MinValue,
            IsActive = (bool)((dynamic)s).isactive
        }).ToList();
    }

    public async Task RevokeSessionAsync(long userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var session = await connection.QuerySingleOrDefaultAsync(
            "SELECT applicationid, ipaddress, useragent FROM security.usersession WHERE id = @Id AND userid = @UserId",
            new { Id = sessionId, UserId = userId });

        await connection.ExecuteAsync(
            "UPDATE security.usersession SET isactive = false, revokeddate = NOW() WHERE id = @Id AND userid = @UserId",
            new { Id = sessionId, UserId = userId });

        if (session is not null)
        {
            long? applicationId = session.applicationid is null ? null : (long)session.applicationid;
            await _auditService.LogAuthenticationEventAsync(
                AuthenticationEventType.LOGOUT, success: true, userId: userId,
                applicationId: applicationId,
                ipAddress: (string?)session.ipaddress,
                userAgent: (string?)session.useragent,
                cancellationToken: cancellationToken);
        }
    }

    private async Task<LoginResponse> CompleteLoginAsync(dynamic user, string clientId, string? ipAddress, string? userAgent, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();

        await _applicationAccess.EnsureCanAuthenticateAsync((long)user.id, clientId, cancellationToken);

        var userIdStr = ((long)user.id).ToString();
        var userTypeCode = await connection.ExecuteScalarAsync<string?>(
            "SELECT code FROM security.usertype WHERE id = @Id", new { Id = (short)user.usertypeid }) ?? "USER";
        var isSuperAdmin = (bool)user.issystemowner ||
            string.Equals(userTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase);
        var hasPanelAccess = isSuperAdmin ||
            string.Equals(userTypeCode, "ADMIN", StringComparison.OrdinalIgnoreCase);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userIdStr),
            new("sub", userIdStr),
            new(ClaimTypes.Email, (string)user.email),
            new("user_type_id", ((short)user.usertypeid).ToString()),
            new("user_type", userTypeCode),
            new("is_system_owner", ((bool)user.issystemowner).ToString().ToLowerInvariant()),
            new("panel_access", hasPanelAccess.ToString().ToLowerInvariant()),
            new("client_id", clientId)
        };

        if (isSuperAdmin)
        {
            var allPermissions = new[]
            {
                "users.read", "users.create", "users.update", "users.delete",
                "domains.read", "domains.create", "domains.update", "domains.delete",
                "companies.read", "companies.create", "companies.update", "companies.delete",
                "applications.read", "applications.create", "applications.update", "applications.delete",
                "roles.read", "roles.create", "roles.update", "roles.delete",
                "permissions.read",
                "administrators.read", "administrators.create", "administrators.update", "administrators.delete",
                "transfers.read", "transfers.create", "transfers.accept", "transfers.reject", "transfers.cancel",
                "mfa.manage",
                "sso.read", "sso.update",
                "audit.read",
                "setup.manage",
                "admin.panel"
            };
            foreach (var p in allPermissions)
                claims.Add(new Claim("permission", p));
        }
        else
        {
            var databasePermissions = await connection.QueryAsync<string>(
                @"SELECT DISTINCT p.code
                  FROM security.rolepermission rp
                  INNER JOIN security.permission p ON p.id = rp.permissionid
                  INNER JOIN (
                      SELECT ud.roleid
                      FROM security.userdomain ud
                      WHERE ud.userid = @UserId AND ud.isactive = true AND ud.isdeleted = false
                      UNION
                      SELECT ua.roleid
                      FROM security.userapplication ua
                      WHERE ua.userid = @UserId AND ua.isactive = true AND ua.isdeleted = false
                        AND ua.roleid IS NOT NULL
                  ) r ON r.roleid = rp.roleid
                  WHERE p.isactive = true",
                new { UserId = (long)user.id });

            var policyCodes = databasePermissions
                .Select(PermissionCatalog.ToPolicyCode)
                .Where(code => code is not null)
                .Select(code => code!)
                .Distinct(StringComparer.Ordinal);

            foreach (var policyCode in policyCodes)
                claims.Add(new Claim("permission", policyCode));
        }

        var accessToken = _jwtTokenService.GenerateAccessToken(claims);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        var refreshTokenHash = _tokenGenerationService.HashToken(refreshToken);

        var app = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM application.application WHERE clientid = @ClientId AND isactive = true AND isdeleted = false",
            new { ClientId = clientId });
        if (app is null) throw new NotFoundException("Application", clientId);

        var sessionId = Guid.NewGuid();
        await connection.ExecuteAsync(
            @"INSERT INTO security.usersession (id, userid, applicationid, sessiontokenhash, refreshtokenhash, ipaddress, useragent, expirationdate)
              VALUES (@Id, @UserId, @ApplicationId, @SessionTokenHash, @RefreshTokenHash, @IpAddress, @UserAgent, NOW() + INTERVAL '1 hour')",
            new { Id = sessionId, UserId = (long)user.id, ApplicationId = (long)app.id,
                  SessionTokenHash = _tokenGenerationService.HashToken(accessToken),
                  RefreshTokenHash = refreshTokenHash,
                  IpAddress = ipAddress ?? "127.0.0.1",
                  UserAgent = userAgent ?? string.Empty });

        var refreshTokenId = Guid.NewGuid();
        await connection.ExecuteAsync(
            @"INSERT INTO application.refreshtoken (id, tokenhash, userid, applicationid, sessionid, scope, expirationdate)
              VALUES (@Id, @TokenHash, @UserId, @ApplicationId, @SessionId, '', NOW() + INTERVAL '30 days')",
            new { Id = refreshTokenId, TokenHash = refreshTokenHash, UserId = (long)user.id, ApplicationId = (long)app.id, SessionId = sessionId });

        await connection.ExecuteAsync("UPDATE security.user SET lastlogindate = NOW() WHERE id = @Id", new { Id = (long)user.id });

        await _auditService.LogAuthenticationEventAsync(
            AuthenticationEventType.LOGIN_SUCCESS, success: true, userId: (long)user.id,
            applicationId: app.id, ipAddress: ipAddress, userAgent: userAgent,
            cancellationToken: cancellationToken);

        return new LoginResponse
        {
            UserId = (long)user.id, Email = (string)user.email, UserName = (string)user.username,
            FirstName = (string)user.firstname, LastName = (string)user.lastname, IsConfirmed = (bool)user.isconfirmed,
            IsMfaActive = (bool)user.isdoublefactoractive, RequiresMfa = false,
            AccessToken = accessToken, RefreshToken = refreshToken, ExpiresIn = 3600, TokenType = "Bearer"
        };
    }
}