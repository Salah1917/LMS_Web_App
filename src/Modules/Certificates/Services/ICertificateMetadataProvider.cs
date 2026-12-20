using Lms.SharedKernel.Common;

namespace Lms.Modules.Certificates.Services;

/// <summary>Student/course/instructor snapshot resolved at issue time.</summary>
public sealed record CertificateMetadata(
    string StudentName,
    string CourseTitle,
    string InstructorName);

/// <summary>
/// Resolves display metadata without Certificates referencing Users/Courses.
/// The host wires a real adapter; the in-memory stub keeps the module usable
/// in isolation.
/// </summary>
public interface ICertificateMetadataProvider
{
    Task<Result<CertificateMetadata>> GetAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);
}