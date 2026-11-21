namespace Auth0rize.Infrastructure.MFA;

public interface IMfaService
{
    string GenerateSecret();
    string GetQrCodeUri(string secret, string email, string issuer);
    bool ValidateCode(string secret, string code);
    IReadOnlyList<string> GenerateBackupCodes(int count = 8);
}
