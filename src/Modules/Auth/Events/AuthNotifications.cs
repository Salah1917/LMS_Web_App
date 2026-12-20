using MediatR;

namespace Lms.Modules.Auth.Events;

public sealed record OtpRequested(
    Guid UserId,
    string Email,
    string OtpCode,
    DateTimeOffset ExpiresAt) : INotification;

public sealed record PasswordResetRequested(
    Guid UserId,
    string Email,
    string ResetToken,
    DateTimeOffset ExpiresAt) : INotification;

public sealed record InstructorRejected(
    Guid ApplicationId,
    Guid UserId,
    string Email,
    string Reason,
    DateTimeOffset OccurredAt) : INotification;