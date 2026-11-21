using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class IdentifyRequestValidator : AbstractValidator<IdentifyRequest>
{
    public IdentifyRequestValidator()
    {
        RuleFor(x => x.EmailOrUserName)
            .NotEmpty().WithMessage("Email or username is required.");
    }
}
