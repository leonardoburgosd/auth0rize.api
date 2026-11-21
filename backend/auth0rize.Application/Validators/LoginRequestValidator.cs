using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.EmailOrUserName)
            .NotEmpty().WithMessage("Email or username is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client ID is required.");
    }
}
