using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Validators;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Validators;

public class CreateUserRequestValidatorTests
{
    private readonly CreateUserRequestValidator _sut = new();

    [Fact]
    public void ValidRequest_NoErrors()
    {
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            UserName = "testuser",
            Password = "StrongP@ss1",
            FirstName = "John",
            LastName = "Doe",
            UserTypeId = 0
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyEmail_HasError()
    {
        var request = new CreateUserRequest
        {
            Email = "",
            UserName = "testuser",
            Password = "StrongP@ss1",
            FirstName = "John",
            LastName = "Doe",
            UserTypeId = 0
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateUserRequest.Email));
    }

    [Fact]
    public void InvalidEmail_HasError()
    {
        var request = new CreateUserRequest
        {
            Email = "not-an-email",
            UserName = "testuser",
            Password = "StrongP@ss1",
            FirstName = "John",
            LastName = "Doe",
            UserTypeId = 0
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateUserRequest.Email));
    }

    [Fact]
    public void ShortPassword_HasError()
    {
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            UserName = "testuser",
            Password = "Ab1!",
            FirstName = "John",
            LastName = "Doe",
            UserTypeId = 0
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateUserRequest.Password));
    }

    [Fact]
    public void EmptyFirstName_HasError()
    {
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            UserName = "testuser",
            Password = "StrongP@ss1",
            FirstName = "",
            LastName = "Doe",
            UserTypeId = 0
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateUserRequest.FirstName));
    }
}
