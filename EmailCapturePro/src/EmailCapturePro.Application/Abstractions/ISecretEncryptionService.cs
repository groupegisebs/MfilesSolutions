namespace EmailCapturePro.Application.Abstractions;

public interface ISecretEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}
