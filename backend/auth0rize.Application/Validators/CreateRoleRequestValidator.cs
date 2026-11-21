using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Code is required.")
            .MaximumLength(50).WithMessage("Code must not exceed 50 characters.")
            .Matches(@"^[A-Z0-9_]+$").WithMessage("Code can only contain uppercase letters, numbers, and underscores.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");

        RuleFor(x => x.Scope)
            .NotEmpty().WithMessage("Scope is required.")
            .Must(s => new[] { "Global", "Domain", "Company", "Application" }.Contains(s))
            .WithMessage("Scope must be one of: Global, Domain, Company, Application.");
    }
}
