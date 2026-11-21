using FluentValidation;
using Auth0rize.Application.DTOs.Requests;

namespace Auth0rize.Application.Validators;

public sealed class CreateApplicationRequestValidator : AbstractValidator<CreateApplicationRequest>
{
    public CreateApplicationRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client ID is required.")
            .MaximumLength(100).WithMessage("Client ID must not exceed 100 characters.");

        RuleFor(x => x.ClientSecret)
            .NotEmpty().WithMessage("Client secret is required.")
            .MaximumLength(200).WithMessage("Client secret must not exceed 200 characters.");

        RuleFor(x => x.RedirectUris)
            .NotEmpty().WithMessage("At least one redirect URI is required.");

        When(x => x.RedirectUris is not null, () =>
        {
            RuleForEach(x => x.RedirectUris)
                .NotEmpty().WithMessage("Redirect URI cannot be empty.")
                .Must(uri => Uri.TryCreate(uri, UriKind.Absolute, out _))
                .WithMessage("Invalid redirect URI format.");
        });
    }
}
