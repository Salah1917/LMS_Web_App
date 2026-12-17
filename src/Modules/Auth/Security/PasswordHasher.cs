using Lms.Modules.Auth.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Auth.Security;

/// <summary>
/// BCrypt password hashing and verification with a work factor of 12, plus a
/// dummy hash used to equalize login timing for unknown emails.
/// </summary>
public static class PasswordHasher
{
    public const int WorkFactor = 12;

    public static readonly string DummyHash = Hash("timing-equalizer-not-a-real-password");

    public static string Hash(string password)
    {
        Guard.ThrowIfNullOrWhiteSpace(password, nameof(password));
        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }

    public static bool Verify(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hash))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static bool IsCompliant(string password) => new PasswordPolicyAttribute().IsValid(password);
}