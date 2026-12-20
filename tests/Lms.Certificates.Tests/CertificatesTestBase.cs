using System.Net.Http.Json;

namespace Lms.Certificates.Tests;

public abstract class CertificatesTestBase : IDisposable
{
    protected abstract CertificatesApiFactory Factory { get; }

    protected HttpClient ClientFor(Guid userId) => Factory.ClientFor(userId);

    protected async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>();
        return value ?? throw new InvalidOperationException($"Response did not contain a {typeof(T).Name}.");
    }

    public void Dispose() => Factory.Dispose();
}