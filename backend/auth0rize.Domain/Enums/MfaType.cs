namespace Auth0rize.Domain.Enums;

public enum MfaType
{
    Totp = 0,
    EmailOtp = 1,
    SmsOtp = 2,
    WebAuthn = 3
}
