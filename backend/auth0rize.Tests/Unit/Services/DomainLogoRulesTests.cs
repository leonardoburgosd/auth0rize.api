using Auth0rize.Application.Services;
using Auth0rize.Domain.Exceptions;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class DomainLogoRulesTests
{
    private const string ValidPngDataUrl =
        "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    [Fact]
    public void EmptyLogo_ReturnsEmpty()
    {
        DomainLogoRules.Normalize(null).Should().BeEmpty();
        DomainLogoRules.Normalize("   ").Should().BeEmpty();
    }

    [Fact]
    public void HttpsUrl_IsAccepted()
    {
        var result = DomainLogoRules.Normalize("https://cdn.example.com/logo.png");

        result.Should().Be("https://cdn.example.com/logo.png");
    }

    [Fact]
    public void Base64Image_IsAccepted()
    {
        var result = DomainLogoRules.Normalize(ValidPngDataUrl);

        result.Should().Be(ValidPngDataUrl);
    }

    [Fact]
    public void NonImageDataUrl_IsRejected()
    {
        var act = () => DomainLogoRules.Normalize("data:text/html;base64,PHNjcmlwdD5hbGVydCgxKTwvc2NyaXB0Pg==");

        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void JavascriptUrl_IsRejected()
    {
        var act = () => DomainLogoRules.Normalize("javascript:alert(1)");

        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void OversizedLogo_IsRejected()
    {
        var oversized = "data:image/png;base64," + new string('A', DomainLogoRules.MaxLength);

        var act = () => DomainLogoRules.Normalize(oversized);

        act.Should().Throw<ValidationException>();
    }
}
