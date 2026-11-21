using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class CreateTransferRequestValidator : AbstractValidator<CreateTransferRequest>
{
    public CreateTransferRequestValidator()
    {
        RuleFor(x => x.FromUserId)
            .GreaterThan(0).WithMessage("Source user ID is required.");

        RuleFor(x => x.ToUserId)
            .GreaterThan(0).WithMessage("Target user ID is required.")
            .NotEqual(x => x.FromUserId).WithMessage("Source and target users must be different.");
    }
}
