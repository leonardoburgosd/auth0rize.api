using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class CreateDomainRequestValidator : AbstractValidator<CreateDomainRequest>
{
    public CreateDomainRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");

        RuleFor(x => x.EmailDomain)
            .NotEmpty().WithMessage("Email domain is required.")
            .MaximumLength(255).WithMessage("Email domain must not exceed 255 characters.")
            .Matches(@"^[a-zA-Z0-9][a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$").WithMessage("Invalid email domain format.");
    }
}
