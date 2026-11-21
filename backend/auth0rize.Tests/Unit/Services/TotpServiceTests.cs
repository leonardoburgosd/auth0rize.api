using Auth0rize.Infrastructure.MFA;
using FluentAssertions;
using OtpNet;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class TotpServiceTests
{
    private readonly TotpService _sut = new();

    [Fact]
    public void GenerateSecret_ReturnsValidBase32()
    {
        var result = _sut.GenerateSecret();

        result.Should().NotBeNullOrEmpty();
        result.Should().MatchRegex("^[A-Z2-7]+=*$");
        var bytes = Base32Encoding.ToBytes(result);
        bytes.Should().HaveCount(20);
    }

    [Fact]
    public void GetQrCodeUri_ContainsCorrectFormat()
    {
        var secret = _sut.GenerateSecret();

        var uri = _sut.GetQrCodeUri(secret, "user@example.com", "TestApp");

        uri.Should().StartWith("otpauth://totp/");
        uri.Should().Contain($"secret={secret}");
        uri.Should().Contain("issuer=TestApp");
        uri.Should().Contain("digits=6");
        uri.Should().Contain("period=30");
    }

    [Fact]
    public void ValidateCode_CorrectCode_ReturnsTrue()
    {
        var secretBytes = new byte[20];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(secretBytes);
        var secret = Base32Encoding.ToString(secretBytes);

        var totp = new Totp(secretBytes);
        var code = totp.ComputeTotp();

        var result = _sut.ValidateCode(secret, code);

        result.Should().BeTrue();
    }

    [Fact]
    public void ValidateCode_WrongCode_ReturnsFalse()
    {
        var secret = _sut.GenerateSecret();

        var result = _sut.ValidateCode(secret, "000000");

        result.Should().BeFalse();
    }
}
