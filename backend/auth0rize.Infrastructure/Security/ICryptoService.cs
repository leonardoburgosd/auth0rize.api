namespace Auth0rize.Infrastructure.Security;

public interface ICryptoService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}
