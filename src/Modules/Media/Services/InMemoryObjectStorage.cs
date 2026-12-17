using System.Collections.Concurrent;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Testable object store used until the MinIO adapter is wired in. Presigned
/// URLs are deterministic and never expose raw bucket paths to callers.
/// </summary>
public sealed class InMemoryObjectStorage(IClock clock) : IObjectStorage
{
    private readonly ConcurrentDictionary<string, (byte[] Content, string ContentType)> _objects = new();
    private long _token;

    public Task<PresignedUpload> CreateUploadUrlAsync(
        string objectKey,
        string contentType,
        long sizeBytes,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var expiresAt = clock.UtcNow.Add(ttl);
        var token = Interlocked.Increment(ref _token);
        var url = $"https://storage.local/upload/{Uri.EscapeDataString(objectKey)}?token={token}&expires={expiresAt.ToUnixTimeSeconds()}";
        return Task.FromResult(new PresignedUpload(url, "PUT", expiresAt));
    }

    public Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(_objects.ContainsKey(objectKey));

    public Task PutAsync(
        string objectKey,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        _objects[objectKey] = (content.ToArray(), contentType);
        return Task.CompletedTask;
    }

    public Task<string> CreateReadUrlAsync(
        string objectKey,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        if (!_objects.ContainsKey(objectKey))
        {
            throw new KeyNotFoundException($"Object '{objectKey}' was not found.");
        }

        var expiresAt = clock.UtcNow.Add(ttl);
        var token = Interlocked.Increment(ref _token);
        var url = $"https://storage.local/read/{Uri.EscapeDataString(objectKey)}?token={token}&expires={expiresAt.ToUnixTimeSeconds()}";
        return Task.FromResult(url);
    }

    public Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        _objects.TryRemove(objectKey, out _);
        return Task.CompletedTask;
    }
}
