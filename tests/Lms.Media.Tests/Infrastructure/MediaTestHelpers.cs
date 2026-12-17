using System.Net.Http.Json;
using System.Text.Json;

namespace Lms.Media.Tests.Infrastructure;

public static class MediaTestHelpers
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void SetUser(HttpClient client, Guid userId)
    {
        client.DefaultRequestHeaders.Remove("X-Test-User-Id");
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
    }

    public static void ClearUser(HttpClient client) =>
        client.DefaultRequestHeaders.Remove("X-Test-User-Id");

    public static MultipartFormDataContent FileContent(
        byte[] bytes,
        string fileName,
        string contentType,
        string fieldName = "file")
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        form.Add(file, fieldName, fileName);
        return form;
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await ReadJsonAsync<T>(response);
    }

    public static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(Json)
            ?? throw new InvalidOperationException("Response did not contain a serializable payload.");

    public static async Task<string> GetErrorCodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.TryGetProperty("code", out var code)
            ? code.GetString() ?? string.Empty
            : string.Empty;
    }
}
