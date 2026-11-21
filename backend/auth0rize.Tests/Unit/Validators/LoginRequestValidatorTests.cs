using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Validators;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Validators;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _sut = new();

    [Fact]
    public void ValidRequest_NoErrors()
    {
        var request = new LoginRequest
        {
            EmailOrUserName = "user@example.com",
            Password = "Password1!",
            ClientId = "my-app"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyEmail_HasError()
    {
        var request = new LoginRequest
        {
            EmailOrUserName = "",
            Password = "Password1!",
            ClientId = "my-app"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(LoginRequest.EmailOrUserName));
    }

    [Fact]
    public void EmptyPassword_HasError()
    {
        var request = new LoginRequest
        {
            EmailOrUserName = "user@example.com",
            Password = "",
            ClientId = "my-app"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(LoginRequest.Password));
    }
}
