using System.Security.Claims;
using Auth0rize.Infrastructure.Auth;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _sut;

    public JwtTokenServiceTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:SigningKey"] = "SuperSecretKeyThatIsLongEnoughForHmacSha256Algorithm!",
                ["Jwt:ExpirationMinutes"] = "60"
            })
            .Build();

        _sut = new JwtTokenService(configuration);
    }

    [Fact]
    public void GenerateAccessToken_ContainsCorrectClaims()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "testuser"),
            new(ClaimTypes.Email, "test@example.com")
        };

        var token = _sut.GenerateAccessToken(claims);

        var principal = _sut.ValidateToken(token);
        principal.Should().NotBeNull();
        principal!.FindFirst(ClaimTypes.Name)!.Value.Should().Be("testuser");
        principal.FindFirst(ClaimTypes.Email)!.Value.Should().Be("test@example.com");
    }

    [Fact]
    public void GenerateAccessToken_HasValidExpiration()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "testuser")
        };

        var token = _sut.GenerateAccessToken(claims);
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        jwtToken.ValidTo.Should().BeAfter(DateTime.UtcNow);
        jwtToken.ValidTo.Should().BeBefore(DateTime.UtcNow.AddMinutes(61));
    }

    [Fact]
    public void ValidateToken_ValidToken_ReturnsPrincipal()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "testuser")
        };
        var token = _sut.GenerateAccessToken(claims);

        var result = _sut.ValidateToken(token);

        result.Should().NotBeNull();
        result!.Identity.Should().NotBeNull();
        result.Identity!.IsAuthenticated.Should().BeTrue();
    }

    [Fact]
    public void ValidateToken_InvalidToken_ReturnsNull()
    {
        var result = _sut.ValidateToken("invalid.token.value");

        result.Should().BeNull();
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsNonEmpty()
    {
        var result = _sut.GenerateRefreshToken();

        result.Should().NotBeNullOrEmpty();
    }
}
