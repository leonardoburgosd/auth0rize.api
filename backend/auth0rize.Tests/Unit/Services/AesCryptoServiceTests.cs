using Auth0rize.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Auth0rize.Tests.Unit.Services;

public class AesCryptoServiceTests
{
    private readonly AesCryptoService _sut;

    public AesCryptoServiceTests()
    {
        var key = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(key);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Encryption:Key"] = Convert.ToBase64String(key)
            })
            .Build();

        _sut = new AesCryptoService(configuration);
    }

    [Fact]
    public void Encrypt_Decrypt_Roundtrip()
    {
        var plainText = "Hello, World! This is a test message.";

        var encrypted = _sut.Encrypt(plainText);
        var decrypted = _sut.Decrypt(encrypted);

        decrypted.Should().Be(plainText);
    }

    [Fact]
    public void Encrypt_DifferentInputs_DifferentOutputs()
    {
        var text1 = "First message";
        var text2 = "Second message";

        var encrypted1 = _sut.Encrypt(text1);
        var encrypted2 = _sut.Encrypt(text2);

        encrypted1.Should().NotBe(encrypted2);
    }

    [Fact]
    public void Decrypt_WithWrongKey_Throws()
    {
        var plainText = "Secret data";
        var encrypted = _sut.Encrypt(plainText);

        var wrongKey = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(wrongKey);

        var wrongConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Encryption:Key"] = Convert.ToBase64String(wrongKey)
            })
            .Build();

        var wrongSut = new AesCryptoService(wrongConfig);

        var act = () => wrongSut.Decrypt(encrypted);
        act.Should().Throw<Exception>();
    }
}
