using Lms.SharedKernel.Common;

namespace Lms.Modules.Certificates.Services;

/// <summary>Snapshot passed to the PDF generator at issue time.</summary>
public sealed record CertificatePdfRequest(
    Guid CertificateId,
    Guid UserId,
    Guid CourseId,
    string StudentName,
    string CourseTitle,
    string InstructorName,
    decimal CompletionPercent,
    DateTimeOffset CompletedAt,
    DateTimeOffset IssuedAt,
    string VerificationCode);

/// <summary>Short-lived signed URL returned to certificate owners.</summary>
public sealed record SignedUrl(string Url, DateTimeOffset ExpiresAt);