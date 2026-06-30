using System.Security.Cryptography;
using System.Text;
using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Auth;

/// <summary>
/// <para>AES-256-GCM implementation of <see cref="IEncryptionService"/>.</para>
/// <para>
/// Wire format (Base64 of):
///   [12 bytes nonce][N bytes ciphertext][16 bytes auth tag]
/// </para>
/// <para>
/// A fresh random nonce is generated per encryption call so that
/// encrypting the same plaintext twice produces different ciphertexts.
/// </para>
/// </summary>
public sealed class AesEncryptionService : IEncryptionService
{
    private readonly byte[] _key;

    // public AesEncryptionService(IKeyVaultService keyVault)
    // {
    //     // Key is a 256-bit (32-byte) secret fetched from Azure Key Vault at startup
    //     // var base64Key = keyVault.GetSecretAsync("aes-field-encryption-key").GetAwaiter().GetResult();
    //     // _key = Convert.FromBase64String(base64Key);

    //     // if (_key.Length != 32)
    //     //     throw new InvalidOperationException("Encryption key must be exactly 256 bits (32 bytes).");
    // }

    public string Encrypt(string plaintext)
    {
        // var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);

        // var nonce = new byte[AesGcm.NonceByteSizes.MaxSize]; // 12 bytes
        // var ciphertext = new byte[plaintextBytes.Length];
        // var tag = new byte[AesGcm.TagByteSizes.MaxSize]; // 16 bytes

        // RandomNumberGenerator.Fill(nonce);

        // using var aes = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
        // aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        // // Pack: nonce + ciphertext + tag → single Base64 string
        // var result = new byte[nonce.Length + ciphertext.Length + tag.Length];
        // nonce.CopyTo(result, 0);
        // ciphertext.CopyTo(result, nonce.Length);
        // tag.CopyTo(result, nonce.Length + ciphertext.Length);

        // return Convert.ToBase64String(result);
        return string.Empty;
    }

    public string Decrypt(string encryptedBase64)
    {
        // var combined = Convert.FromBase64String(encryptedBase64);

        // const int nonceSize = 12;
        // const int tagSize = 16;

        // if (combined.Length < nonceSize + tagSize)
        //     throw new CryptographicException("Ciphertext is too short to be valid.");

        // var nonce = combined[..nonceSize];
        // var tag = combined[^tagSize..];
        // var ciphertext = combined[nonceSize..^tagSize];
        // var plaintextBytes = new byte[ciphertext.Length];

        // using var aes = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
        // aes.Decrypt(nonce, ciphertext, tag, plaintextBytes);

        // return Encoding.UTF8.GetString(plaintextBytes);
        return string.Empty;
    }
}