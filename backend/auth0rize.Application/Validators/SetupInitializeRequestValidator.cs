using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class SetupInitializeRequestValidator : AbstractValidator<SetupInitializeRequest>
{
    public SetupInitializeRequestValidator()
    {
        RuleFor(x => x.OwnerEmail)
            .NotEmpty().WithMessage("Owner email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(x => x.OwnerUserName)
            .NotEmpty().WithMessage("Owner username is required.")
            .MinimumLength(3).WithMessage("Owner username must be at least 3 characters.")
            .MaximumLength(50).WithMessage("Owner username must not exceed 50 characters.");

        RuleFor(x => x.OwnerPassword)
            .NotEmpty().WithMessage("Owner password is required.")
            .MinimumLength(8).WithMessage("Owner password must be at least 8 characters.")
            .Matches(@"[A-Z]").WithMessage("Owner password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Owner password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Owner password must contain at least one digit.");

        RuleFor(x => x.OwnerConfirmPassword)
            .NotEmpty().WithMessage("Password confirmation is required.")
            .Equal(x => x.OwnerPassword).WithMessage("Passwords do not match.");

        RuleFor(x => x.OwnerFirstName)
            .NotEmpty().WithMessage("Owner first name is required.")
            .MaximumLength(100).WithMessage("Owner first name must not exceed 100 characters.");

        RuleFor(x => x.OwnerLastName)
            .NotEmpty().WithMessage("Owner last name is required.")
            .MaximumLength(100).WithMessage("Owner last name must not exceed 100 characters.");
    }
}
