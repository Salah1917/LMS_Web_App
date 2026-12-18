using System.Net.Http.Json;

namespace Lms.Analytics.Tests;

public abstract class AnalyticsTestBase : IDisposable
{
    protected abstract AnalyticsApiFactory Factory { get; }

    protected HttpClient ClientFor(Guid userId, string? role = null) => Factory.ClientFor(userId, role);

    protected async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>();
        return value ?? throw new InvalidOperationException($"Response did not contain a {typeof(T).Name}.");
    }

    public void Dispose() => Factory.Dispose();
}
