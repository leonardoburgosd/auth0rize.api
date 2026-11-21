using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client ID is required.");
    }
}
