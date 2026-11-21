using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Dapper;
using Microsoft.IdentityModel.Tokens;
using Auth0rize.Infrastructure.Auth;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Security;

namespace Auth0rize.Infrastructure.OIDC;

public sealed class OidcService(
    IPostgresConnectionFactory db,
    IJwtTokenService jwtTokenService,
    ITokenGenerationService tokenGenerationService,
    IPasswordHasher passwordHasher) : IOidcService
{
    public async Task<AuthorizationCodeResult> GenerateAuthorizationCodeAsync(
        long userId,
        string clientId,
        string redirectUri,
        string? scope,
        string? codeChallenge,
        string? codeChallengeMethod,
        CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();

        var application = await connection.QuerySingleOrDefaultAsync<ApplicationRecord>(
            ApplicationQueries.GetByClientId,
            new { ClientId = clientId });

        if (application is null || !application.IsActive)
            throw new InvalidOperationException("Application not found or inactive.");

        var registeredRedirects = await connection.QueryAsync<string>(
            ApplicationQueries.GetRedirectUriValues,
            new { ApplicationId = application.Id });

        if (!registeredRedirects.Any(u => string.Equals(u, redirectUri, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Unknown client_id or unregistered redirect_uri.");

        var code = tokenGenerationService.GenerateAuthorizationCode();
        var codeHash = tokenGenerationService.HashToken(code);
        var codeId = Guid.NewGuid();
        var expirationDate = DateTime.UtcNow.AddMinutes(5);
        await connection.ExecuteAsync(
            AuthorizationCodeQueries.Create,
            new
            {
                Id = codeId,
                CodeHash = codeHash,
                UserId = userId,
                ApplicationId = application.Id,
                RedirectUri = redirectUri,
                CodeChallenge = codeChallenge,
                CodeChallengeMethod = codeChallengeMethod,
                Scope = scope,
                ExpirationDate = expirationDate
            });

        return new AuthorizationCodeResult
        {
            Id = codeId,
            Code = code,
            ExpirationDate = expirationDate
        };
    }

    public async Task<TokenExchangeResult> ExchangeCodeForTokensAsync(
        string code,
        string clientId,
        string clientSecret,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();

        var application = await connection.QuerySingleOrDefaultAsync<ApplicationRecord>(
            ApplicationQueries.GetByClientId,
            new { ClientId = clientId });

        if (application is null || !application.IsActive)
            throw new InvalidOperationException("Application not found or inactive.");

        VerifyClientSecret(application, clientSecret);

        var codeHash = tokenGenerationService.HashToken(code);
        var authCode = await connection.QuerySingleOrDefaultAsync<AuthorizationCodeRecord>(
            AuthorizationCodeQueries.GetByHash,
            new { CodeHash = codeHash });

        if (authCode is null)
            throw new InvalidOperationException("Invalid or expired authorization code.");

        if (authCode.ApplicationId != application.Id)
            throw new InvalidOperationException("Authorization code does not belong to this application.");

        if (authCode.RedirectUri != redirectUri)
            throw new InvalidOperationException("Redirect URI mismatch.");

        if (!string.IsNullOrEmpty(authCode.CodeChallenge))
        {
            if (string.IsNullOrEmpty(codeVerifier))
                throw new InvalidOperationException("Code verifier is required.");

            if (!ValidateCodeVerifier(codeVerifier, authCode.CodeChallenge, authCode.CodeChallengeMethod ?? "S256"))
                throw new InvalidOperationException("Invalid code verifier.");
        }

        var user = await connection.QuerySingleOrDefaultAsync<UserRecord>(
            UserQueries.GetById,
            new { Id = authCode.UserId });

        if (user is null || !user.IsActive)
            throw new InvalidOperationException("User not found or inactive.");

        var claims = BuildTokenClaims(user, application.ClientId, authCode.Scope);
        var accessToken = jwtTokenService.GenerateAccessToken(claims);
        var refreshToken = tokenGenerationService.GenerateRefreshToken();
        var refreshTokenHash = tokenGenerationService.HashToken(refreshToken);

        var sessionId = Guid.NewGuid();
        await connection.ExecuteAsync(
            SessionQueries.Create,
            new
            {
                Id = sessionId,
                UserId = user.Id,
                ApplicationId = application.Id,
                SessionTokenHash = tokenGenerationService.HashToken(accessToken),
                RefreshTokenHash = refreshTokenHash,
                IpAddress = (string?)null,
                UserAgent = (string?)null,
                ExpirationDate = DateTime.UtcNow.AddDays(30)
            });

        await connection.ExecuteAsync(
            RefreshTokenQueries.Create,
            new
            {
                Id = Guid.NewGuid(),
                TokenHash = refreshTokenHash,
                UserId = user.Id,
                ApplicationId = application.Id,
                SessionId = sessionId,
                Scope = authCode.Scope,
                ExpirationDate = DateTime.UtcNow.AddDays(30)
            });

        await connection.ExecuteAsync(AuthorizationCodeQueries.MarkUsed, new { Id = authCode.Id });

        return new TokenExchangeResult
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            TokenType = "Bearer",
            ExpiresIn = 3600,
            IdToken = jwtTokenService.GenerateIdToken(BuildIdTokenClaims(user), application.ClientId)
        };
    }

    public async Task<TokenExchangeResult> RefreshTokensAsync(
        string refreshToken,
        string clientId,
        string clientSecret,
        CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();

        var application = await connection.QuerySingleOrDefaultAsync<ApplicationRecord>(
            ApplicationQueries.GetByClientId,
            new { ClientId = clientId });

        if (application is null || !application.IsActive)
            throw new InvalidOperationException("Application not found or inactive.");

        VerifyClientSecret(application, clientSecret);

        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new InvalidOperationException("Refresh token is required.");

        var stored = await connection.QuerySingleOrDefaultAsync<RefreshTokenRecord>(
            RefreshTokenQueries.GetByHash,
            new { TokenHash = tokenGenerationService.HashToken(refreshToken) });

        if (stored is null)
            throw new InvalidOperationException("Invalid or expired refresh token.");

        if (stored.ApplicationId != application.Id)
            throw new InvalidOperationException("Refresh token does not belong to this application.");

        var user = await connection.QuerySingleOrDefaultAsync<UserRecord>(
            UserQueries.GetById,
            new { Id = stored.UserId });

        if (user is null || !user.IsActive)
            throw new InvalidOperationException("User not found or inactive.");

        var newRefreshToken = tokenGenerationService.GenerateRefreshToken();
        var newRefreshTokenId = Guid.NewGuid();

        await connection.ExecuteAsync(
            RefreshTokenQueries.Create,
            new
            {
                Id = newRefreshTokenId,
                TokenHash = tokenGenerationService.HashToken(newRefreshToken),
                UserId = stored.UserId,
                ApplicationId = stored.ApplicationId,
                SessionId = stored.SessionId,
                Scope = stored.Scope,
                ExpirationDate = DateTime.UtcNow.AddDays(30)
            });

        await connection.ExecuteAsync(
            RefreshTokenQueries.Replace,
            new { Id = stored.Id, ReplacedByTokenId = newRefreshTokenId });

        var claims = BuildTokenClaims(user, application.ClientId, stored.Scope);
        var accessToken = jwtTokenService.GenerateAccessToken(claims);

        return new TokenExchangeResult
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            TokenType = "Bearer",
            ExpiresIn = 3600,
            IdToken = jwtTokenService.GenerateIdToken(BuildIdTokenClaims(user), application.ClientId)
        };
    }

    public async Task<IntrospectResult?> IntrospectTokenAsync(
        string token,
        string? tokenTypeHint,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        if (tokenTypeHint != "refresh_token")
        {
            var fromAccess = IntrospectAccessToken(token);
            if (fromAccess is not null)
                return fromAccess;
        }

        await using var connection = db.CreateConnection();
        var fromRefresh = await IntrospectRefreshTokenAsync(connection, token);
        if (fromRefresh is not null)
            return fromRefresh;

        if (tokenTypeHint == "refresh_token")
            return IntrospectAccessToken(token);

        return null;
    }

    public async Task RevokeTokenAsync(
        string token,
        string? tokenTypeHint,
        string? clientId,
        string? clientSecret,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return;

        await using var connection = db.CreateConnection();
        var stored = await connection.QuerySingleOrDefaultAsync<RefreshTokenRecord>(
            RefreshTokenQueries.GetByHash,
            new { TokenHash = tokenGenerationService.HashToken(token) });

        if (stored is null)
            return;

        if (!string.IsNullOrWhiteSpace(clientId))
        {
            var application = await connection.QuerySingleOrDefaultAsync<ApplicationRecord>(
                ApplicationQueries.GetByClientId,
                new { ClientId = clientId });

            if (application is null || !application.IsActive || application.Id != stored.ApplicationId)
                throw new UnauthorizedAccessException("Invalid client.");

            VerifyClientSecret(application, clientSecret ?? string.Empty);
        }

        await connection.ExecuteAsync(RefreshTokenQueries.Revoke, new { Id = stored.Id });
    }

    private void VerifyClientSecret(ApplicationRecord application, string clientSecret)
    {
        if (!application.IsConfidential)
            return;

        var isValid = !string.IsNullOrEmpty(clientSecret)
            && !string.IsNullOrEmpty(application.ClientSecretHash)
            && application.ClientSecretHash.StartsWith("$2", StringComparison.Ordinal)
            && passwordHasher.VerifyPassword(clientSecret, application.ClientSecretHash);

        if (!isValid)
            throw new UnauthorizedAccessException("Invalid client secret.");
    }

    private IntrospectResult? IntrospectAccessToken(string token)
    {
        if (jwtTokenService.ValidateToken(token) is null)
            return null;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var scopes = jwt.Claims.Where(c => c.Type == "scope").Select(c => c.Value);

        return new IntrospectResult
        {
            Active = true,
            Sub = jwt.Claims.FirstOrDefault(c => c.Type == "sub")?.Value,
            ClientId = jwt.Claims.FirstOrDefault(c => c.Type == "client_id")?.Value,
            Scope = string.Join(' ', scopes),
            Exp = jwt.Payload.Expiration,
            Iat = jwt.Payload.IssuedAt == default
                ? null
                : new DateTimeOffset(DateTime.SpecifyKind(jwt.Payload.IssuedAt, DateTimeKind.Utc)).ToUnixTimeSeconds(),
            Iss = jwt.Payload.Iss,
            TokenType = "Bearer"
        };
    }

    private async Task<IntrospectResult?> IntrospectRefreshTokenAsync(System.Data.IDbConnection connection, string token)
    {
        var stored = await connection.QuerySingleOrDefaultAsync<RefreshTokenRecord>(
            RefreshTokenQueries.GetByHash,
            new { TokenHash = tokenGenerationService.HashToken(token) });

        if (stored is null)
            return null;

        var application = await connection.QuerySingleOrDefaultAsync<ApplicationRecord>(
            ApplicationQueries.GetById,
            new { Id = stored.ApplicationId });

        return new IntrospectResult
        {
            Active = true,
            Sub = stored.UserId.ToString(),
            ClientId = application?.ClientId,
            Scope = stored.Scope,
            Exp = new DateTimeOffset(DateTime.SpecifyKind(stored.ExpirationDate, DateTimeKind.Utc)).ToUnixTimeSeconds(),
            TokenType = "refresh_token"
        };
    }

    public async Task<UserInfoResult> GetUserInfoAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        var principal = jwtTokenService.ValidateToken(accessToken);
        if (principal is null)
            throw new UnauthorizedAccessException("Invalid access token.");

        var userIdClaim = principal.FindFirst("sub")
            ?? principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)
            ?? principal.FindFirst("UserId");
        if (userIdClaim is null || !long.TryParse(userIdClaim.Value, out var userId))
            throw new UnauthorizedAccessException("Invalid user claim.");

        await using var connection = db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<UserRecord>(
            UserQueries.GetById,
            new { Id = userId });

        if (user is null || !user.IsActive)
            throw new InvalidOperationException("User not found or inactive.");

        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email),
            new("email_verified", user.IsConfirmed.ToString().ToLowerInvariant())
        };

        if (!string.IsNullOrEmpty(user.UserName))
            claims.Add(new Claim("preferred_username", user.UserName));

        if (!string.IsNullOrEmpty(user.FirstName))
            claims.Add(new Claim("given_name", user.FirstName));

        if (!string.IsNullOrEmpty(user.LastName))
            claims.Add(new Claim("family_name", user.LastName));

        return new UserInfoResult
        {
            UserId = user.Id,
            Email = user.Email,
            UserName = user.UserName,
            FirstName = user.FirstName,
            LastName = user.LastName,
            EmailVerified = user.IsConfirmed,
            Claims = claims.AsReadOnly()
        };
    }

    public bool ValidateCodeVerifier(string codeVerifier, string codeChallenge, string codeChallengeMethod)
    {
        if (codeChallengeMethod == "S256")
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.ASCII.GetBytes(codeVerifier);
            var hash = sha256.ComputeHash(bytes);
            var computed = Base64UrlEncoder.Encode(hash);
            return computed == codeChallenge;
        }

        if (codeChallengeMethod == "plain")
            return codeVerifier == codeChallenge;

        return false;
    }

    private static List<Claim> BuildTokenClaims(UserRecord user, string clientId, string? scope)
    {
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email),
            new("client_id", clientId)
        };

        if (!string.IsNullOrEmpty(user.UserName))
            claims.Add(new Claim("preferred_username", user.UserName));

        if (!string.IsNullOrEmpty(user.FirstName))
            claims.Add(new Claim("given_name", user.FirstName));

        if (!string.IsNullOrEmpty(user.LastName))
            claims.Add(new Claim("family_name", user.LastName));

        claims.Add(new Claim("email_verified", user.IsConfirmed.ToString().ToLowerInvariant()));
        claims.Add(new Claim("user_type", user.UserTypeCode));
        claims.Add(new Claim("is_system_owner", user.IsSystemOwner.ToString().ToLowerInvariant()));

        if (!string.IsNullOrEmpty(scope))
        {
            foreach (var s in scope.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                claims.Add(new Claim("scope", s));
        }

        return claims;
    }

    private static List<Claim> BuildIdTokenClaims(UserRecord user)
    {
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email),
            new("email_verified", user.IsConfirmed.ToString().ToLowerInvariant()),
            new("auth_time", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        if (!string.IsNullOrEmpty(user.UserName))
            claims.Add(new Claim("preferred_username", user.UserName));

        if (!string.IsNullOrEmpty(user.FirstName))
            claims.Add(new Claim("given_name", user.FirstName));

        if (!string.IsNullOrEmpty(user.LastName))
            claims.Add(new Claim("family_name", user.LastName));

        return claims;
    }
}

internal sealed class ApplicationRecord
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string? ClientSecretHash { get; set; }
    public bool IsConfidential { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}

internal sealed class AuthorizationCodeRecord
{
    public Guid Id { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long ApplicationId { get; set; }
    public string RedirectUri { get; set; } = string.Empty;
    public string? CodeChallenge { get; set; }
    public string? CodeChallengeMethod { get; set; }
    public string? Scope { get; set; }
    public DateTime ExpirationDate { get; set; }
    public DateTime? UsedDate { get; set; }
}

internal sealed class RefreshTokenRecord
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long ApplicationId { get; set; }
    public Guid? SessionId { get; set; }
    public string? Scope { get; set; }
    public DateTime ExpirationDate { get; set; }
    public DateTime? RevokedDate { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
    public DateTime RegistrationDate { get; set; }
}

internal sealed class UserRecord
{
    public long Id { get; set; }
    public short UserTypeId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public bool IsActive { get; set; }
    public bool IsConfirmed { get; set; }
    public bool IsDoubleFactorActive { get; set; }
    public bool IsSystemOwner { get; set; }
    public string UserTypeCode { get; set; } = string.Empty;
    public string UserTypeName { get; set; } = string.Empty;
}
