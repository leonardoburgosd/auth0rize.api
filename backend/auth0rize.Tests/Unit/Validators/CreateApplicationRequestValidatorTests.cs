using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Validators;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Validators;

public class CreateApplicationRequestValidatorTests
{
    private readonly CreateApplicationRequestValidator _sut = new();

    [Fact]
    public void ValidRequest_NoErrors()
    {
        var request = new CreateApplicationRequest
        {
            Name = "My App",
            Description = "Test application",
            ClientId = "app-client-123",
            ClientSecret = "secret-value",
            RedirectUris = new List<string> { "https://example.com/callback" }
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyName_HasError()
    {
        var request = new CreateApplicationRequest
        {
            Name = "",
            Description = "Test application",
            ClientId = "app-client-123",
            ClientSecret = "secret-value",
            RedirectUris = new List<string> { "https://example.com/callback" }
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(CreateApplicationRequest.Name));
    }

    [Fact]
    public void EmptyClientId_HasError()
    {
        var request = new CreateApplicationRequest
        {
            Name = "My App",
            Description = "Test application",
            ClientId = "",
            ClientSecret = "secret-value",
            RedirectUris = new List<string> { "https://example.com/callback" }
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(CreateApplicationRequest.ClientId));
    }
}
