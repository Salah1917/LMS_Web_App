namespace Lms.Modules.Analytics.Services;

/// <summary>
/// Cache seam for analytics read models. Keeps caching concerns out of the
/// domain and application layers; production implementations can use
/// IDistributedCache (Redis) or IMemoryCache.
/// </summary>
public interface ICacheProvider
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpirationRelativeToNow = null,
        CancellationToken cancellationToken = default) where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

/// <summary>In-memory cache provider for tests and development.</summary>
public sealed class InMemoryCacheProvider : ICacheProvider
{
    private static readonly System.Collections.Generic.Dictionary<string, object> _cache = [];

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        _cache.TryGetValue(key, out var value);
        return Task.FromResult(value as T);
    }

    public Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpirationRelativeToNow = null,
        CancellationToken cancellationToken = default) where T : class
    {
        _cache[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _cache.Remove(key);
        return Task.CompletedTask;
    }
}
