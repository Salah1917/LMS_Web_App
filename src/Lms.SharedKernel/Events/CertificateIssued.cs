using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Certificates after a certificate row and PDF reference are
/// persisted. Consumers (notifications, analytics) react without referencing
/// the Certificates module.
/// </summary>
public sealed record CertificateIssued(
    Guid CertificateId,
    Guid UserId,
    Guid CourseId,
    string VerificationCode,
    DateTimeOffset IssuedAt) : INotification;