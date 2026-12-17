using MediatR;

namespace Lms.Modules.Auth.Events;

public sealed record UserRegistered(
    Guid UserId,
    string Email,
    string FullName,
    string RequestedRole,
    DateTimeOffset OccurredAt) : INotification;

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

public sealed record InstructorApproved(
    Guid ApplicationId,
    Guid UserId,
    string Email,
    string FullName,
    DateTimeOffset OccurredAt) : INotification;

public sealed record InstructorRejected(
    Guid ApplicationId,
    Guid UserId,
    string Email,
    string Reason,
    DateTimeOffset OccurredAt) : INotification;