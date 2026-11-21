using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class TokenRequestValidator : AbstractValidator<TokenRequest>
{
    public TokenRequestValidator()
    {
        RuleFor(x => x.GrantType)
            .NotEmpty().WithMessage("Grant type is required.");

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client ID is required.");

        When(x => x.GrantType == "authorization_code", () =>
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Authorization code is required.");

            RuleFor(x => x.RedirectUri)
                .NotEmpty().WithMessage("Redirect URI is required.");
        });

        When(x => x.GrantType == "refresh_token", () =>
        {
            RuleFor(x => x.RefreshToken)
                .NotEmpty().WithMessage("Refresh token is required.");
        });

        When(x => x.GrantType == "client_credentials", () =>
        {
            RuleFor(x => x.ClientSecret)
                .NotEmpty().WithMessage("Client secret is required for client_credentials grant.");
        });
    }
}
