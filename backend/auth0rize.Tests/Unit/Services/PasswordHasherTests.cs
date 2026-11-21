using Auth0rize.Infrastructure.Security;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class PasswordHasherTests
{
    private readonly BCryptPasswordHasher _sut = new();

    [Fact]
    public void HashPassword_ReturnsHash()
    {
        var result = _sut.HashPassword("TestPassword123!");

        result.Should().NotBeNullOrEmpty();
        result.Should().StartWith("$2a$");
    }

    [Fact]
    public void VerifyPassword_CorrectPassword_ReturnsTrue()
    {
        var password = "SecureP@ss1";
        var hash = _sut.HashPassword(password);

        var result = _sut.VerifyPassword(password, hash);

        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_WrongPassword_ReturnsFalse()
    {
        var hash = _sut.HashPassword("CorrectPassword1!");

        var result = _sut.VerifyPassword("WrongPassword1!", hash);

        result.Should().BeFalse();
    }

    [Fact]
    public void HashPassword_DifferentHashes_SamePassword()
    {
        var password = "SamePassword1!";

        var hash1 = _sut.HashPassword(password);
        var hash2 = _sut.HashPassword(password);

        hash1.Should().NotBe(hash2);
        _sut.VerifyPassword(password, hash1).Should().BeTrue();
        _sut.VerifyPassword(password, hash2).Should().BeTrue();
    }
}
