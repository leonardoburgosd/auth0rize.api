using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.MFA;
using Auth0rize.Infrastructure.Security;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class MfaApplicationService : IMfaApplicationService
{
    private const string SuperAdminCountSql = """
        SELECT COUNT(*)
        FROM security.user u
        INNER JOIN security.usertype ut ON ut.id = u.usertypeid
        WHERE ut.code = 'SUPERADMIN'
          AND u.isactive = true
          AND u.isdeleted = false
        """;

    private readonly IPostgresConnectionFactory _db;
    private readonly IMfaService _mfaService;
    private readonly IMfaChallengeService _mfaChallengeService;
    private readonly ICryptoService _cryptoService;
    private readonly IPasswordHasher _passwordHasher;

    public MfaApplicationService(IPostgresConnectionFactory db, IMfaService mfaService, IMfaChallengeService mfaChallengeService, ICryptoService cryptoService, IPasswordHasher passwordHasher)
    {
        _db = db; _mfaService = mfaService; _mfaChallengeService = mfaChallengeService; _cryptoService = cryptoService; _passwordHasher = passwordHasher;
    }

    public async Task<MfaSetupResponse> SetupAsync(MfaSetupRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id AND isdeleted = false", new { Id = request.UserId });
        if (user is null) throw new NotFoundException("User", request.UserId);

        var secret = _mfaService.GenerateSecret();
        var qrCodeUri = _mfaService.GetQrCodeUri(secret, user.Email, request.Issuer ?? "Auth0rize SSO");
        var backupCodes = _mfaService.GenerateBackupCodes();
        var encryptedSecret = _cryptoService.Encrypt(secret);

        await connection.ExecuteAsync(
            @"INSERT INTO security.usermfa (userid, mfatype, secretencrypted, isactive, isverified)
              VALUES (@UserId, @MfaType, @SecretEncrypted, true, false)
              ON CONFLICT (userid, mfatype) DO UPDATE SET secretencrypted = @SecretEncrypted, isactive = true, isverified = false",
            new { request.UserId, request.MfaType, SecretEncrypted = encryptedSecret });

        var mfaId = await connection.ExecuteScalarAsync<long>(
            "SELECT id FROM security.usermfa WHERE userid = @UserId AND mfatype = @MfaType",
            new { request.UserId, request.MfaType });

        return new MfaSetupResponse { UserMfaId = mfaId, Secret = secret, QrCodeUri = qrCodeUri, BackupCodes = backupCodes };
    }

    public async Task ConfirmAsync(MfaConfirmRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var mfa = await connection.QuerySingleOrDefaultAsync<UserMfa>("SELECT * FROM security.usermfa WHERE id = @Id AND userid = @UserId", new { Id = request.UserMfaId, request.UserId });
        if (mfa is null) throw new NotFoundException("MFA Configuration", request.UserMfaId);
        var secret = _cryptoService.Decrypt(mfa.SecretEncrypted);
        var isValid = _mfaService.ValidateCode(secret, request.Code);
        if (!isValid) throw new ValidationException("Code", "Invalid MFA code.");
        await connection.ExecuteAsync("UPDATE security.usermfa SET isverified = true WHERE id = @Id", new { Id = request.UserMfaId });
        await connection.ExecuteAsync("UPDATE security.user SET isdoublefactoractive = true WHERE id = @Id", new { request.UserId });
    }

    public async Task<MfaVerifyResponse> VerifyAsync(MfaVerifyRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var challenge = await connection.QuerySingleOrDefaultAsync<MfaChallenge>("SELECT * FROM security.mfachallenge WHERE id = @Id", new { Id = request.ChallengeId });
        if (challenge is null) throw new NotFoundException("MFA Challenge", request.ChallengeId);
        if (challenge.UsedDate is not null) throw new UnauthorizedException("Challenge already used.");
        if (challenge.ExpirationDate < DateTime.UtcNow) throw new UnauthorizedException("Challenge expired.");

        var codeHash = _passwordHasher.HashPassword(request.Code);
        var (isValid, isLockedOut) = await _mfaChallengeService.ValidateCodeAsync(request.ChallengeId, codeHash, 5, cancellationToken);
        if (isLockedOut) throw new UnauthorizedException("Too many failed attempts.");
        if (!isValid) throw new UnauthorizedException("Invalid MFA code.");

        return new MfaVerifyResponse { IsValid = true };
    }

    public async Task DisableAsync(MfaDisableRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>("SELECT * FROM security.user WHERE id = @Id", new { Id = request.UserId });
        if (user is null) throw new NotFoundException("User", request.UserId);

        var userTypeCode = await connection.ExecuteScalarAsync<string?>(
            @"SELECT ut.code
              FROM security.user u
              LEFT JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.id = @UserId", new { UserId = request.UserId });

        if (user.IsSystemOwner || string.Equals(userTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase))
        {
            var superAdminCount = await connection.ExecuteScalarAsync<int>(SuperAdminCountSql);
            var message = superAdminCount <= 1
                ? "No puedes deshabilitar la autenticación de doble factor: eres el único superadministrador activo del sistema. Primero cambia tu rango a Administrador (sin capacidad de crear cuentas de usuario)."
                : "No puedes deshabilitar la autenticación de doble factor mientras tu rango sea Superadministrador. Primero cambia tu rango a Administrador (sin capacidad de crear cuentas de usuario).";
            throw new ForbiddenException(message);
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid password.");
        var mfa = await connection.QuerySingleOrDefaultAsync<UserMfa>("SELECT * FROM security.usermfa WHERE id = @Id AND userid = @UserId", new { Id = request.UserMfaId, request.UserId });
        if (mfa is null) throw new NotFoundException("MFA Configuration", request.UserMfaId);
        var secret = _cryptoService.Decrypt(mfa.SecretEncrypted);
        if (!_mfaService.ValidateCode(secret, request.Code))
            throw new UnauthorizedException("Invalid MFA code.");
        await connection.ExecuteAsync("UPDATE security.usermfa SET isactive = false WHERE id = @Id", new { Id = request.UserMfaId });
        var activeMfaCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM security.usermfa WHERE userid = @UserId AND isactive = true AND id != @Id", new { request.UserId, request.UserMfaId });
        if (activeMfaCount == 0)
            await connection.ExecuteAsync("UPDATE security.user SET isdoublefactoractive = false WHERE id = @Id", new { request.UserId });
    }

    public async Task<MfaStatusResponse> GetStatusAsync(long userId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var isSystemOwner = await connection.ExecuteScalarAsync<bool?>(
            "SELECT issystemowner FROM security.user WHERE id = @UserId", new { UserId = userId }) ?? false;
        var userTypeCode = await connection.ExecuteScalarAsync<string?>(
            @"SELECT ut.code
              FROM security.user u
              LEFT JOIN security.usertype ut ON ut.id = u.usertypeid
              WHERE u.id = @UserId", new { UserId = userId });
        var superAdminCount = await connection.ExecuteScalarAsync<int>(SuperAdminCountSql);

        var isSuperAdmin = isSystemOwner
            || string.Equals(userTypeCode, "SUPERADMIN", StringComparison.OrdinalIgnoreCase);

        var mfa = await connection.QuerySingleOrDefaultAsync("SELECT id, userid, mfatype, isactive, isverified FROM security.usermfa WHERE userid = @UserId AND isactive = true", new { UserId = userId });
        if (mfa is null)
            return new MfaStatusResponse
            {
                Id = 0,
                IsEnabled = false,
                IsVerified = false,
                MfaType = string.Empty,
                IsSuperAdmin = isSuperAdmin,
                CanDisable = !isSuperAdmin,
                SuperAdminCount = superAdminCount
            };

        return new MfaStatusResponse
        {
            Id = mfa.id,
            IsEnabled = mfa.isactive,
            IsVerified = mfa.isverified,
            MfaType = mfa.mfatype ?? string.Empty,
            IsSuperAdmin = isSuperAdmin,
            CanDisable = !isSuperAdmin,
            SuperAdminCount = superAdminCount
        };
    }

    public async Task<IReadOnlyList<MfaStatusResponse>> GetAllByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var mfas = await connection.QueryAsync<UserMfa>("SELECT * FROM security.usermfa WHERE userid = @UserId", new { UserId = userId });
        return mfas.Select(m => new MfaStatusResponse { Id = m.Id, IsEnabled = m.IsActive, IsVerified = m.IsVerified, MfaType = m.MfaType }).ToList();
    }
}
