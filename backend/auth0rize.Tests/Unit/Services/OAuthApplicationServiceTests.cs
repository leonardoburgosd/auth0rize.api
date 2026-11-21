using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.Services;
using Auth0rize.Infrastructure.OIDC;
using FluentAssertions;
using Moq;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class OAuthApplicationServiceTests
{
    private readonly Mock<IOidcService> _oidcService = new();
    private readonly OAuthApplicationService _sut;

    public OAuthApplicationServiceTests()
    {
        _sut = new OAuthApplicationService(_oidcService.Object, null!);
    }

    [Fact]
    public async Task RequestAuthorizationCodeAsync_ValidRequest_DelegatesAndMaps()
    {
        _oidcService
            .Setup(s => s.GenerateAuthorizationCodeAsync(6, "client-1", "https://cb", "openid", "challenge", "S256", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorizationCodeResult
            {
                Id = Guid.NewGuid(),
                Code = "generated-code",
                ExpirationDate = DateTime.UtcNow.AddMinutes(5)
            });

        var request = new AuthorizeCodeRequest
        {
            ResponseType = "code",
            ClientId = "client-1",
            RedirectUri = "https://cb",
            Scope = "openid",
            State = "abc123",
            CodeChallenge = "challenge",
            CodeChallengeMethod = "S256"
        };

        var result = await _sut.RequestAuthorizationCodeAsync(6, request);

        result.Code.Should().Be("generated-code");
        result.State.Should().Be("abc123");
        result.RedirectUri.Should().Be("https://cb");
        _oidcService.Verify(s => s.GenerateAuthorizationCodeAsync(6, "client-1", "https://cb", "openid", "challenge", "S256", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RequestAuthorizationCodeAsync_InvalidPkceMethod_ThrowsWithoutGenerating()
    {
        var request = new AuthorizeCodeRequest
        {
            ResponseType = "code",
            ClientId = "client-1",
            RedirectUri = "https://cb",
            CodeChallenge = "challenge",
            CodeChallengeMethod = "S512"
        };

        var act = () => _sut.RequestAuthorizationCodeAsync(6, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("code_challenge_method must be 'S256' or 'plain'.");
        _oidcService.Verify(s => s.GenerateAuthorizationCodeAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RequestAuthorizationCodeAsync_WhenOidcRejects_PropagatesException()
    {
        _oidcService
            .Setup(s => s.GenerateAuthorizationCodeAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unknown client_id or unregistered redirect_uri."));

        var request = new AuthorizeCodeRequest
        {
            ResponseType = "code",
            ClientId = "unknown",
            RedirectUri = "https://evil"
        };

        var act = () => _sut.RequestAuthorizationCodeAsync(6, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Unknown client_id or unregistered redirect_uri.");
    }

    [Fact]
    public async Task ExchangeCodeAsync_WithResult_MapsToTokenResponse()
    {
        _oidcService
            .Setup(s => s.ExchangeCodeForTokensAsync("code-1", "client-1", "secret-1", "https://cb", "verifier", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TokenExchangeResult
            {
                AccessToken = "access-token",
                RefreshToken = "refresh-token",
                TokenType = "Bearer",
                ExpiresIn = 3600,
                IdToken = "id-token"
            });

        var result = await _sut.ExchangeCodeAsync("code-1", "client-1", "secret-1", "https://cb", "verifier");

        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token");
        result.TokenType.Should().Be("Bearer");
        result.ExpiresIn.Should().Be(3600);
        result.IdToken.Should().Be("id-token");
    }

    [Fact]
    public async Task ExchangeCodeAsync_WhenOidcThrows_PropagatesException()
    {
        _oidcService
            .Setup(s => s.ExchangeCodeForTokensAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invalid or expired authorization code."));

        var act = () => _sut.ExchangeCodeAsync("bad-code", "client-1", "secret-1", "https://cb", null);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Invalid or expired authorization code.");
    }

    [Fact]
    public async Task RefreshTokenAsync_DelegatesWithArguments_AndMapsResult()
    {
        _oidcService
            .Setup(s => s.RefreshTokensAsync("rt-1", "client-1", "secret-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TokenExchangeResult
            {
                AccessToken = "new-access",
                RefreshToken = "new-refresh",
                TokenType = "Bearer",
                ExpiresIn = 3600,
                IdToken = "new-id"
            });

        var result = await _sut.RefreshTokenAsync("rt-1", "client-1", "secret-1");

        result.AccessToken.Should().Be("new-access");
        result.RefreshToken.Should().Be("new-refresh");
        result.IdToken.Should().Be("new-id");
        _oidcService.Verify(s => s.RefreshTokensAsync("rt-1", "client-1", "secret-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task IntrospectTokenAsync_WhenOidcReturnsNull_ReturnsInactiveResponse()
    {
        _oidcService
            .Setup(s => s.IntrospectTokenAsync("unknown", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IntrospectResult?)null);

        var result = await _sut.IntrospectTokenAsync("unknown", null);

        result.Active.Should().BeFalse();
        result.Sub.Should().BeNull();
        result.ClientId.Should().BeNull();
    }

    [Fact]
    public async Task IntrospectTokenAsync_WithResult_MapsFields()
    {
        _oidcService
            .Setup(s => s.IntrospectTokenAsync("jwt", "access_token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IntrospectResult
            {
                Active = true,
                Sub = "6",
                ClientId = "client-1",
                Scope = "openid profile email",
                Exp = 1760000000,
                Iat = 1759996400,
                Iss = "Auth0rize",
                TokenType = "Bearer"
            });

        var result = await _sut.IntrospectTokenAsync("jwt", "access_token");

        result.Active.Should().BeTrue();
        result.Sub.Should().Be("6");
        result.ClientId.Should().Be("client-1");
        result.Scope.Should().Be("openid profile email");
        result.Exp.Should().Be(1760000000);
        result.Iat.Should().Be(1759996400);
        result.Iss.Should().Be("Auth0rize");
        result.TokenType.Should().Be("Bearer");
    }

    [Fact]
    public async Task RevokeTokenAsync_DelegatesToOidcService()
    {
        _oidcService
            .Setup(s => s.RevokeTokenAsync("rt-1", "refresh_token", "client-1", "secret-1", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.RevokeTokenAsync("rt-1", "refresh_token", "client-1", "secret-1");

        _oidcService.Verify(s => s.RevokeTokenAsync("rt-1", "refresh_token", "client-1", "secret-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUserInfoAsync_MapsToUserInfoResponse()
    {
        _oidcService
            .Setup(s => s.GetUserInfoAsync("jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserInfoResult
            {
                UserId = 6,
                Email = "owner@example.com",
                UserName = "owner",
                FirstName = "Own",
                LastName = "Er",
                EmailVerified = true
            });

        var result = await _sut.GetUserInfoAsync("jwt");

        result.UserId.Should().Be(6);
        result.Email.Should().Be("owner@example.com");
        result.UserName.Should().Be("owner");
        result.FirstName.Should().Be("Own");
        result.LastName.Should().Be("Er");
        result.EmailVerified.Should().BeTrue();
    }
}
