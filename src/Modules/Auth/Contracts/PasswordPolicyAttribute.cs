using System.ComponentModel.DataAnnotations;

namespace Lms.Modules.Auth.Contracts;

/// <summary>
/// Enforces the LMS password policy: at least 8 characters, one uppercase
/// letter, and one non-alphanumeric character.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PasswordPolicyAttribute : ValidationAttribute
{
    public const string PolicyMessage =
        "Password must be at least 8 characters and include at least one uppercase letter and one special character.";

    public PasswordPolicyAttribute()
    {
        ErrorMessage = PolicyMessage;
    }

    public override bool IsValid(object? value)
    {
        if (value is not string password || password.Length == 0)
        {
            return false;
        }

        return password.Length >= 8
            && password.Any(char.IsUpper)
            && password.Any(character => !char.IsLetterOrDigit(character));
    }

    public override string FormatErrorMessage(string name) => PolicyMessage;
}