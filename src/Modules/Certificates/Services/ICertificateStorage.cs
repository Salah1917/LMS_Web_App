namespace Lms.Modules.Certificates.Services;

/// <summary>
/// Stores PDF bytes and exposes short-lived signed URLs. In production this is
/// replaced by S3/MinIO presigned storage; the interface keeps object storage
/// and signing out of the application/domain layers.
/// </summary>
public interface ICertificateStorage
{
    Task<string> SavePdfAsync(string storageKey, byte[] pdf, CancellationToken cancellationToken = default);

    Task<SignedUrl> CreateDownloadUrlAsync(
        string storageKey,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);
}