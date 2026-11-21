using System.Security.Cryptography;
using System.Text;

namespace Auth0rize.Infrastructure.Auth;

public sealed class TokenGenerationService : ITokenGenerationService
{
    private const int AuthorizationCodeLength = 32;
    private const int RefreshTokenLength = 64;
    private const int SecurityTokenLength = 32;

    public string GenerateAuthorizationCode()
    {
        return GenerateSecureRandomBase64(AuthorizationCodeLength);
    }

    public string GenerateRefreshToken()
    {
        return GenerateSecureRandomBase64(RefreshTokenLength);
    }

    public string GenerateSecurityToken()
    {
        return GenerateSecureRandomBase64(SecurityTokenLength);
    }

    public string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    private static string GenerateSecureRandomBase64(int byteLength)
    {
        var bytes = new byte[byteLength];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }
}
