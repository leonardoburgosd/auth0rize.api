using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class MfaSetupRequestValidator : AbstractValidator<MfaSetupRequest>
{
    public MfaSetupRequestValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("User ID is required.");

        RuleFor(x => x.MfaType)
            .NotEmpty().WithMessage("MFA type is required.")
            .Must(t => new[] { "TOTP", "EMAIL_OTP", "SMS_OTP", "WEBAUTHN" }.Contains(t.ToUpperInvariant()))
            .WithMessage("MFA type must be one of: TOTP, EMAIL_OTP, SMS_OTP, WEBAUTHN.");
    }
}
