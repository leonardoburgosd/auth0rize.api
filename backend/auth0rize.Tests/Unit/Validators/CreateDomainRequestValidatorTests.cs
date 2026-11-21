using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Validators;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Validators;

public class CreateDomainRequestValidatorTests
{
    private readonly CreateDomainRequestValidator _sut = new();

    [Fact]
    public void ValidRequest_NoErrors()
    {
        var request = new CreateDomainRequest
        {
            Name = "Corporate Domain",
            Description = "Main corporate domain",
            EmailDomain = "example.com"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyName_HasError()
    {
        var request = new CreateDomainRequest
        {
            Name = "",
            Description = "Description",
            EmailDomain = "example.com"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(CreateDomainRequest.Name));
    }

    [Fact]
    public void LongName_HasError()
    {
        var request = new CreateDomainRequest
        {
            Name = new string('a', 201),
            Description = "Description",
            EmailDomain = "example.com"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(CreateDomainRequest.Name));
    }
}
