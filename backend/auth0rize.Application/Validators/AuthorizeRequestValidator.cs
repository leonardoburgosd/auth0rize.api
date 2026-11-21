using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class AuthorizeRequestValidator : AbstractValidator<AuthorizeRequest>
{
    public AuthorizeRequestValidator()
    {
        RuleFor(x => x.ResponseType)
            .NotEmpty().WithMessage("Response type is required.")
            .Equal("code").WithMessage("Only 'code' response type is supported.");

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client ID is required.");

        RuleFor(x => x.RedirectUri)
            .NotEmpty().WithMessage("Redirect URI is required.")
            .Must(uri => Uri.TryCreate(uri, UriKind.Absolute, out _))
            .WithMessage("Invalid redirect URI format.");

        When(x => !string.IsNullOrEmpty(x.CodeChallengeMethod), () =>
        {
            RuleFor(x => x.CodeChallengeMethod)
                .Must(m => m == "S256" || m == "plain")
                .WithMessage("Code challenge method must be 'S256' or 'plain'.");

            RuleFor(x => x.CodeChallenge)
                .NotEmpty().WithMessage("Code challenge is required when code challenge method is specified.");
        });
    }
}
