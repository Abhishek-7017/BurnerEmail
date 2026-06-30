namespace BurnerEmail.Application.Common.Interfaces;

/// <summary>
/// Provides symmetric AES-256-GCM encryption for sensitive fields
/// stored in the database — primarily MFA secrets.
///
/// The encryption key is stored in Azure Key Vault and injected
/// via the Infrastructure implementation at runtime.
/// </summary>
public interface IEncryptionService
{
    /// <summary>
    /// Encrypts plaintext and returns a Base64-encoded ciphertext
    /// containing the nonce, ciphertext, and authentication tag.
    /// </summary>
    string Encrypt(string plaintext);

    /// <summary>
    /// Decrypts a Base64-encoded ciphertext produced by <see cref="Encrypt"/>.
    /// Throws <see cref="CryptographicException"/> if the tag verification fails.
    /// </summary>
    string Decrypt(string ciphertext);
}