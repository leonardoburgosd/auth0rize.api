using System.Security.Cryptography;
using System.Text;
using OtpNet;

namespace Auth0rize.Infrastructure.MFA;

public sealed class TotpService : IMfaService
{
    public string GenerateSecret()
    {
        var secretBytes = new byte[20];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(secretBytes);
        return Base32Encoding.ToString(secretBytes);
    }

    public string GetQrCodeUri(string secret, string email, string issuer)
    {
        var encodedIssuer = Uri.EscapeDataString(issuer);
        var encodedEmail = Uri.EscapeDataString(email);
        return $"otpauth://totp/{encodedIssuer}:{encodedEmail}?secret={secret}&issuer={encodedIssuer}&digits=6&period=30";
    }

    public bool ValidateCode(string secret, string code)
    {
        var secretBytes = Base32Encoding.ToBytes(secret);
        var totp = new Totp(secretBytes);
        return totp.VerifyTotp(code, out _, new VerificationWindow(1, 1));
    }

    public IReadOnlyList<string> GenerateBackupCodes(int count = 8)
    {
        var codes = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var bytes = new byte[4];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            codes.Add(Convert.ToHexString(bytes).ToLowerInvariant());
        }
        return codes;
    }
}
