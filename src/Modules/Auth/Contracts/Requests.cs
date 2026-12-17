using System.ComponentModel.DataAnnotations;

namespace Lms.Modules.Auth.Contracts;

public sealed record RegisterRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email,
    [param: Required, StringLength(200, MinimumLength = 1)] string FullName,
    [param: Required, PasswordPolicy] string Password,
    string? Role);

public sealed record LoginRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email,
    [param: Required] string Password);

public sealed record VerifyOtpRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email,
    [param: Required, RegularExpression(@"^\d{6}$", ErrorMessage = "otp_code must be 6 digits.")] string OtpCode);

public sealed record ResendOtpRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email);

public sealed record ForgotPasswordRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email);

public sealed record ResetPasswordRequest(
    [param: Required, StringLength(256, MinimumLength = 1)] string Token,
    [param: Required, PasswordPolicy] string NewPassword);

public sealed record DecideInstructorApplicationRequest(
    [param: Required] bool Approve,
    string? Reason);