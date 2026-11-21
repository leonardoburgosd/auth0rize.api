using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Validators;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Validators;

public class SetupInitializeRequestValidatorTests
{
    private readonly SetupInitializeRequestValidator _sut = new();

    [Fact]
    public void ValidRequest_NoErrors()
    {
        var request = new SetupInitializeRequest
        {
            OwnerEmail = "owner@example.com",
            OwnerUserName = "admin",
            OwnerPassword = "StrongP@ss1",
            OwnerConfirmPassword = "StrongP@ss1",
            OwnerFirstName = "John",
            OwnerLastName = "Doe"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void PasswordMismatch_HasError()
    {
        var request = new SetupInitializeRequest
        {
            OwnerEmail = "owner@example.com",
            OwnerUserName = "admin",
            OwnerPassword = "StrongP@ss1",
            OwnerConfirmPassword = "DifferentP@ss1",
            OwnerFirstName = "John",
            OwnerLastName = "Doe"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(SetupInitializeRequest.OwnerConfirmPassword));
    }

    [Fact]
    public void InvalidEmail_HasError()
    {
        var request = new SetupInitializeRequest
        {
            OwnerEmail = "not-an-email",
            OwnerUserName = "admin",
            OwnerPassword = "StrongP@ss1",
            OwnerConfirmPassword = "StrongP@ss1",
            OwnerFirstName = "John",
            OwnerLastName = "Doe"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(SetupInitializeRequest.OwnerEmail));
    }

    [Fact]
    public void ShortPassword_HasError()
    {
        var request = new SetupInitializeRequest
        {
            OwnerEmail = "owner@example.com",
            OwnerUserName = "admin",
            OwnerPassword = "Ab1!",
            OwnerConfirmPassword = "Ab1!",
            OwnerFirstName = "John",
            OwnerLastName = "Doe"
        };

        var result = _sut.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x =>
            x.PropertyName == nameof(SetupInitializeRequest.OwnerPassword));
    }
}
