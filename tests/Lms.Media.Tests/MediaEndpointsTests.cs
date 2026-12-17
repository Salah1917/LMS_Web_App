using System.Net;
using System.Net.Http.Json;
using Lms.Media.Tests.Infrastructure;
using Lms.Modules.Media.Contracts;
using Lms.Modules.Media.Domain;
using Xunit;

namespace Lms.Media.Tests;

public sealed class MediaEndpointsTests : IClassFixture<MediaApiFactory>
{
    private readonly MediaApiFactory _factory;
    private readonly HttpClient _client;

    public MediaEndpointsTests(MediaApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UploadUrl_returns_presigned_put_url_with_one_hour_expiry()
    {
        var lessonId = Guid.NewGuid();
        var response = await CreateUploadAsync(lessonId, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await MediaTestHelpers.ReadAsync<VideoUploadUrlResponse>(response);
        Assert.Equal(lessonId, body.LessonId);
        Assert.Equal("PUT", body.Method);
        Assert.StartsWith("https://storage.local/upload/", body.UploadUrl);
        Assert.StartsWith($"raw-videos/{lessonId}/", body.ObjectKey);
        Assert.InRange(
            body.ExpiresAt,
            _factory.Clock.UtcNow.AddMinutes(59),
            _factory.Clock.UtcNow.AddHours(1).AddMinutes(1));
        Assert.Equal(MediaLimits.MaxVideoSizeBytes, body.MaxSizeBytes);
    }

    [Fact]
    public async Task UploadUrl_with_disallowed_type_returns_422()
    {
        var response = await CreateUploadAsync(Guid.NewGuid(), Guid.NewGuid(), "clip.avi", "video/x-msvideo");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("video_type_not_allowed", await MediaTestHelpers.GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task UploadUrl_with_oversized_file_returns_413()
    {
        var response = await CreateUploadAsync(
            Guid.NewGuid(), Guid.NewGuid(), "movie.mp4", "video/mp4", MediaLimits.MaxVideoSizeBytes + 1);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("video_size_invalid", await MediaTestHelpers.GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task Instructor_endpoints_require_authentication()
    {
        MediaTestHelpers.ClearUser(_client);
        var response = await _client.PostAsJsonAsync(
            $"/api/instructor/lessons/{Guid.NewGuid()}/video/upload-url",
            new { file_name = "lesson.mp4", size_bytes = 1024L, content_type = "video/mp4" },
            MediaTestHelpers.Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Complete_without_stored_object_returns_409()
    {
        var lessonId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        await CreateUploadAsync(lessonId, instructorId);

        var response = await _client.PostAsync($"/api/instructor/lessons/{lessonId}/video/complete", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("video_object_missing", await MediaTestHelpers.GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task Complete_with_stored_object_transitions_to_processing_and_enqueues()
    {
        var lessonId = Guid.NewGuid();
        var upload = await StartProcessingAsync(lessonId, Guid.NewGuid());

        Assert.Equal(VideoState.Processing.ToString(), upload.State);
        Assert.Equal(lessonId.ToString(), upload.JobId);

        var statusResponse = await _client.GetAsync($"/api/instructor/lessons/{lessonId}/video");
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        var status = await MediaTestHelpers.ReadAsync<VideoStatusResponse>(statusResponse);
        Assert.Equal("Processing", status.State);
        Assert.Equal(0, status.ProgressPercent);
        Assert.Equal(1, status.Attempts);
        Assert.Empty(status.Renditions);
    }

    [Fact]
    public async Task Stream_while_processing_returns_409_with_state()
    {
        var lessonId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        await StartProcessingAsync(lessonId, Guid.NewGuid());
        _factory.AccessGuard.GrantStudentAccess(lessonId, studentId);
        MediaTestHelpers.SetUser(_client, studentId);

        var response = await _client.GetAsync($"/api/lessons/{lessonId}/stream");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await MediaTestHelpers.ReadJsonAsync<StreamUnavailableResponse>(response);
        Assert.Equal("Processing", body.State);
    }

    [Fact]
    public async Task Stream_without_access_returns_403()
    {
        var lessonId = Guid.NewGuid();
        await StartProcessingAsync(lessonId, Guid.NewGuid());
        MediaTestHelpers.SetUser(_client, Guid.NewGuid());

        var response = await _client.GetAsync($"/api/lessons/{lessonId}/stream");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Transcoding_success_publishes_event_and_unlocks_signed_stream()
    {
        var lessonId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var uploaded = await CreateUploadAsync(lessonId, instructorId);
        var uploadBody = await MediaTestHelpers.ReadAsync<VideoUploadUrlResponse>(uploaded);
        await _factory.Storage.PutAsync(uploadBody.ObjectKey, "raw"u8.ToArray(), "video/mp4");
        await _client.PostAsync($"/api/instructor/lessons/{lessonId}/video/complete", null);

        _factory.Transcoder.SourceWidth = 1280;
        _factory.Transcoder.SourceHeight = 720;
        _factory.Transcoder.DurationSeconds = 480;
        await _factory.ProcessTranscodingAsync(lessonId);

        var statusResponse = await _client.GetAsync($"/api/instructor/lessons/{lessonId}/video");
        var status = await MediaTestHelpers.ReadAsync<VideoStatusResponse>(statusResponse);
        Assert.Equal("Ready", status.State);
        Assert.Equal(100, status.ProgressPercent);
        Assert.Equal(480, status.DurationSeconds);
        Assert.Equal(new[] { "360p", "720p" }, status.Renditions.Select(r => r.Label));
        Assert.Contains(_factory.Events.Processed, e => e.LessonId == lessonId);
        Assert.False(await _factory.Storage.ExistsAsync(uploadBody.ObjectKey));

        _factory.AccessGuard.GrantStudentAccess(lessonId, studentId);
        MediaTestHelpers.SetUser(_client, studentId);
        var streamResponse = await _client.GetAsync($"/api/lessons/{lessonId}/stream");
        Assert.Equal(HttpStatusCode.OK, streamResponse.StatusCode);
        var stream = await MediaTestHelpers.ReadAsync<StreamResponse>(streamResponse);
        Assert.StartsWith("https://storage.local/read/", stream.PlaylistUrl);
        Assert.InRange(
            stream.ExpiresAt,
            _factory.Clock.UtcNow.AddHours(4).AddMinutes(-1),
            _factory.Clock.UtcNow.AddHours(4).AddMinutes(1));
    }

    [Fact]
    public async Task Transcoding_failure_after_three_attempts_publishes_failure_event()
    {
        var lessonId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        var uploaded = await CreateUploadAsync(lessonId, instructorId);
        var uploadBody = await MediaTestHelpers.ReadAsync<VideoUploadUrlResponse>(uploaded);
        await _factory.Storage.PutAsync(uploadBody.ObjectKey, "raw"u8.ToArray(), "video/mp4");
        await _client.PostAsync($"/api/instructor/lessons/{lessonId}/video/complete", null);

        _factory.Transcoder.FailuresRemaining = MediaLimits.MaxTranscodingAttempts;
        await _factory.ProcessTranscodingAsync(lessonId);

        var statusResponse = await _client.GetAsync($"/api/instructor/lessons/{lessonId}/video");
        var status = await MediaTestHelpers.ReadAsync<VideoStatusResponse>(statusResponse);
        Assert.Equal("Failed", status.State);
        Assert.Equal(MediaLimits.MaxTranscodingAttempts, status.Attempts);
        Assert.NotNull(status.Error);
        var failure = Assert.Single(_factory.Events.Failed, e => e.LessonId == lessonId);
        Assert.Equal(MediaLimits.MaxTranscodingAttempts, failure.Attempts);
    }

    [Fact]
    public async Task Resource_upload_and_list_return_signed_download_urls()
    {
        var lessonId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        _factory.AccessGuard.SetOwner(lessonId, instructorId);
        MediaTestHelpers.SetUser(_client, instructorId);

        var form = MediaTestHelpers.FileContent("%PDF-1.7 sample"u8.ToArray(), "notes.pdf", "application/pdf");
        var response = await _client.PostAsync($"/api/instructor/lessons/{lessonId}/resources", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var resource = await MediaTestHelpers.ReadAsync<ResourceResponse>(response);
        Assert.Equal("notes.pdf", resource.FileName);
        Assert.StartsWith("https://storage.local/read/", resource.DownloadUrl);

        var listResponse = await _client.GetAsync($"/api/lessons/{lessonId}/resources");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var items = await MediaTestHelpers.ReadAsync<IReadOnlyList<ResourceResponse>>(listResponse);
        Assert.Single(items);
        Assert.Equal(resource.Id, items[0].Id);
    }

    [Fact]
    public async Task Resource_with_fake_magic_bytes_returns_422()
    {
        var lessonId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        _factory.AccessGuard.SetOwner(lessonId, instructorId);
        MediaTestHelpers.SetUser(_client, instructorId);
        var form = MediaTestHelpers.FileContent("not a pdf"u8.ToArray(), "notes.pdf", "application/pdf");

        var response = await _client.PostAsync($"/api/instructor/lessons/{lessonId}/resources", form);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("resource_magic_bytes_invalid", await MediaTestHelpers.GetErrorCodeAsync(response));
    }

    [Fact]
    public async Task Image_upload_returns_three_variants()
    {
        MediaTestHelpers.SetUser(_client, Guid.NewGuid());
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01 };
        var form = MediaTestHelpers.FileContent(png, "avatar.png", "image/png");
        form.Add(new StringContent("avatar"), "kind");

        var response = await _client.PostAsync("/api/media/images", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var image = await MediaTestHelpers.ReadAsync<ImageResponse>(response);
        Assert.Equal("Avatar", image.Kind);
        Assert.Equal(3, image.Variants.Count);
        Assert.Equal(new[] { "small", "medium", "large" }, image.Variants.Select(v => v.Label));
        Assert.All(image.Variants, v => Assert.StartsWith("https://storage.local/read/", v.Url));
    }

    private async Task<VideoCompleteResponse> StartProcessingAsync(Guid lessonId, Guid instructorId)
    {
        var uploadResponse = await CreateUploadAsync(lessonId, instructorId);
        var upload = await MediaTestHelpers.ReadAsync<VideoUploadUrlResponse>(uploadResponse);
        await _factory.Storage.PutAsync(upload.ObjectKey, "raw"u8.ToArray(), "video/mp4");

        var complete = await _client.PostAsync($"/api/instructor/lessons/{lessonId}/video/complete", null);
        Assert.Equal(HttpStatusCode.Accepted, complete.StatusCode);
        return await MediaTestHelpers.ReadAsync<VideoCompleteResponse>(complete);
    }

    private Task<HttpResponseMessage> CreateUploadAsync(
        Guid lessonId,
        Guid instructorId,
        string fileName = "lesson.mp4",
        string contentType = "video/mp4",
        long sizeBytes = 1024)
    {
        _factory.AccessGuard.SetOwner(lessonId, instructorId);
        MediaTestHelpers.SetUser(_client, instructorId);
        return _client.PostAsJsonAsync(
            $"/api/instructor/lessons/{lessonId}/video/upload-url",
            new { file_name = fileName, size_bytes = sizeBytes, content_type = contentType },
            MediaTestHelpers.Json);
    }
}
