using Lms.SharedKernel.Common;

namespace Lms.Modules.Certificates.Services;

/// <summary>Standalone metadata stub. The host replaces this with an adapter that reads
/// Users/Courses through public seams before issuing real certificates.</summary>
public sealed class InMemoryCertificateMetadataProvider : ICertificateMetadataProvider
{
    public Task<Result<CertificateMetadata>> GetAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var metadata = new CertificateMetadata(
            $"Student {userId:N}",
            $"Course {courseId:N}",
            "Instructor");

        return Task.FromResult(Result<CertificateMetadata>.Success(metadata));
    }
}