using System.Text.Json.Serialization;

namespace Lms.Modules.Certificates.Contracts;

/// <summary>Certificate representation returned to its owner.</summary>
public sealed record CertificateResponse(
    Guid Id,
    [property: JsonPropertyName("student_name")] string StudentName,
    [property: JsonPropertyName("course_title")] string CourseTitle,
    [property: JsonPropertyName("instructor_name")] string InstructorName,
    [property: JsonPropertyName("completion_percent")] decimal CompletionPercent,
    [property: JsonPropertyName("completed_at")] DateTimeOffset CompletedAt,
    [property: JsonPropertyName("issued_at")] DateTimeOffset IssuedAt,
    [property: JsonPropertyName("verification_code")] string VerificationCode);

/// <summary>Signed download URL returned by the owner-only download endpoint.</summary>
public sealed record CertificateDownloadResponse(
    Guid CertificateId,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAt);

/// <summary>Public verification response. Unknown codes return <c>valid: false</c> with HTTP 200.</summary>
public sealed record CertificateVerificationResponse(
    [property: JsonPropertyName("valid")] bool Valid,
    [property: JsonPropertyName("student_name")] string? StudentName,
    [property: JsonPropertyName("course_title")] string? CourseTitle,
    [property: JsonPropertyName("issued_at")] DateTimeOffset? IssuedAt);