using System.Security.Cryptography;
using System.Text;
using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Auth;

public class PasswordHasher : IPasswordHasher
{
    public string Hash(string plainText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainText);

        var bytes = Encoding.UTF8.GetBytes(plainText);
        var hashBytes = MD5.HashData(bytes);

        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public bool Verify(string plainText, string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainText);
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);

        var computedHash = Hash(plainText);

        return string.Equals(
            computedHash,
            hash,
            StringComparison.OrdinalIgnoreCase);
    }
}
