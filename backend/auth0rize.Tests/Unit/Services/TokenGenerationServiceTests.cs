using Auth0rize.Infrastructure.Auth;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class TokenGenerationServiceTests
{
    private readonly TokenGenerationService _sut = new();

    [Fact]
    public void GenerateAuthorizationCode_ReturnsHash()
    {
        var result = _sut.GenerateAuthorizationCode();

        result.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GenerateSecurityToken_ReturnsValidToken()
    {
        var result = _sut.GenerateSecurityToken();

        result.Should().NotBeNullOrEmpty();
        var bytes = Convert.FromBase64String(result);
        bytes.Should().HaveCount(32);
    }

    [Fact]
    public void HashToken_ReturnsConsistentHash()
    {
        var token = "test-token-to-hash";

        var hash1 = _sut.HashToken(token);
        var hash2 = _sut.HashToken(token);

        hash1.Should().Be(hash2);
        hash1.Should().NotBeNullOrEmpty();
    }
}
