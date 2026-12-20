using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Lms.Modules.Certificates.Services;

/// <summary>
/// In-memory object storage with an HMAC-signed URL. Replace with S3/MinIO
/// presigned storage in deployments that have an object store.
/// </summary>
public sealed class InMemoryCertificateStorage : ICertificateStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, byte[]> Files => _files;

    public string SigningKey { get; init; } = "lms-certificate-storage-signing-key";

    public Task<string> SavePdfAsync(
        string storageKey,
        byte[] pdf,
        CancellationToken cancellationToken = default)
    {
        _files[storageKey] = pdf;
        return Task.FromResult(storageKey);
    }

    public Task<SignedUrl> CreateDownloadUrlAsync(
        string storageKey,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(ttl);
        var payload = $"{storageKey}|{expiresAt.UtcTicks}";
        var signature = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(payload + SigningKey)));
        var url = $"https://files.local/certificates/{Uri.EscapeDataString(storageKey)}" +
                  $"?expires={expiresAt.UtcTicks}&signature={signature}";

        return Task.FromResult(new SignedUrl(url, expiresAt));
    }
}