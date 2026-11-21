using System.Security.Claims;

namespace Auth0rize.Infrastructure.Auth;

public interface IJwtTokenService
{
    string GenerateAccessToken(IEnumerable<Claim> claims);
    string GenerateIdToken(IEnumerable<Claim> claims, string clientId);
    string GenerateRefreshToken();
    ClaimsPrincipal? ValidateToken(string token);
}
