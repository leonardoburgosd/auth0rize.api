namespace Auth0rize.Infrastructure.Auth;

public interface ITokenGenerationService
{
    string GenerateAuthorizationCode();
    string GenerateRefreshToken();
    string GenerateSecurityToken();
    string HashToken(string token);
}
