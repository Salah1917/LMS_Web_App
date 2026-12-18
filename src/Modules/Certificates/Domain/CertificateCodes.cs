using System.Security.Cryptography;

namespace Lms.Modules.Certificates.Domain;

/// <summary>Generates unguessable 12-character base32 verification codes.</summary>
public static class CertificateCodes
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Generate(int length = Certificate.CodeLength)
    {
        if (length <= 0 || length > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Code length must be between one and 64.");
        }

        var characters = new char[length];
        for (var index = 0; index < length; index++)
        {
            characters[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new string(characters);
    }
}