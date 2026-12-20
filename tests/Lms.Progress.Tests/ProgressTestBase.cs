using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Lms.Modules.Progress.Contracts;

namespace Lms.Progress.Tests;

public abstract class ProgressTestBase : IDisposable
{
    protected abstract ProgressApiFactory Factory { get; }

    protected HttpClient ClientFor(Guid userId)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    protected void SeedCourse(
        Guid courseId,
        params (Guid LessonId, int DurationSeconds, int SectionSortOrder, int SortOrder)[] lessons)
        => Factory.SeedCourse(courseId, lessons);

    protected void SeedEnrollment(Guid userId, Guid courseId) => Factory.SeedAccess(userId, courseId);

    protected Task<HttpResponseMessage> PutPositionAsync(
        HttpClient client,
        Guid lessonId,
        double positionSeconds)
    {
        var json = JsonSerializer.Serialize(new { position_seconds = positionSeconds });
        return client.PutAsync(
            $"/api/lessons/{lessonId}/position",
            new StringContent(json, Encoding.UTF8, MediaTypeHeaderValue.Parse("application/json")));
    }

    protected async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>();
        return value ?? throw new InvalidOperationException($"Response did not contain a {typeof(T).Name}.");
    }

    public void Dispose() => Factory.Dispose();
}