using System.Security.Cryptography;
using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Email;

public class BurnerAddressGenerator : IBurnerAddressGenerator
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

    private const int DefaultLength = 12;
    public string GenerateLocalPart()
    {
        Span<byte> bytes = stackalloc byte[DefaultLength];

        RandomNumberGenerator.Fill(bytes);

        Span<char> result = stackalloc char[DefaultLength];

        for (var i = 0; i < bytes.Length; i++)
        {
            result[i] = Alphabet[bytes[i] % Alphabet.Length];
        }

        return new string(result);
    }
}
