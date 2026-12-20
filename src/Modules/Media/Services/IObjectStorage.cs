namespace Lms.Modules.Media.Services;

/// <summary>Metadata for a presigned direct-to-storage upload.</summary>
public sealed record PresignedUpload(string Url, string Method, DateTimeOffset ExpiresAt);

/// <summary>
/// Clean seam over the object store. The production implementation maps this to
/// MinIO; tests use an in-memory implementation. No storage SDK leaks into the domain.
/// </summary>
public interface IObjectStorage
{
    Task<PresignedUpload> CreateUploadUrlAsync(
        string objectKey,
        string contentType,
        long sizeBytes,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken = default);

    Task PutAsync(
        string objectKey,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<string> CreateReadUrlAsync(
        string objectKey,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default);
}
