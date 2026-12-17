using System.ComponentModel.DataAnnotations;

namespace Lms.Modules.Auth.Contracts;

public sealed record RegisterRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required, StringLength(200, MinimumLength = 1)] string FullName,
    [property: Required, PasswordPolicy] string Password,
    string? Role);

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required] string Password);

public sealed record VerifyOtpRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required, RegularExpression(@"^\d{6}$", ErrorMessage = "otp_code must be 6 digits.")] string OtpCode);

public sealed record ResendOtpRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email);

public sealed record ForgotPasswordRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email);

public sealed record ResetPasswordRequest(
    [property: Required, StringLength(256, MinimumLength = 1)] string Token,
    [property: Required, PasswordPolicy] string NewPassword);

public sealed record DecideInstructorApplicationRequest(
    [property: Required] bool Approve,
    string? Reason);