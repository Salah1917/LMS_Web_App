using System.Text.Json.Serialization;

namespace Lms.Modules.Media.Contracts;

/// <summary>Request for a short-lived direct-to-storage video upload URL.</summary>
public sealed class VideoUploadUrlRequest
{
    [JsonPropertyName("file_name")]
    public string? FileName { get; set; }

    [JsonPropertyName("size_bytes")]
    public long SizeBytes { get; set; }

    [JsonPropertyName("content_type")]
    public string? ContentType { get; set; }
}

/// <summary>Presigned upload metadata returned to the browser.</summary>
public sealed record VideoUploadUrlResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("upload_url")] string UploadUrl,
    [property: JsonPropertyName("object_key")] string ObjectKey,
    [property: JsonPropertyName("method")] string Method,
    [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAt,
    [property: JsonPropertyName("max_size_bytes")] long MaxSizeBytes);

/// <summary>Acknowledgement that a transcoding job has been queued.</summary>
public sealed record VideoCompleteResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("state")] string State,
    [property: JsonPropertyName("job_id")] string JobId,
    [property: JsonPropertyName("accepted_at")] DateTimeOffset AcceptedAt);

/// <summary>Current processing status of a lesson video.</summary>
public sealed record VideoStatusResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("state")] string State,
    [property: JsonPropertyName("progress_percent")] int ProgressPercent,
    [property: JsonPropertyName("duration_seconds")] int? DurationSeconds,
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("attempts")] int Attempts,
    [property: JsonPropertyName("renditions")] IReadOnlyList<RenditionResponse> Renditions);

/// <summary>A generated HLS rendition.</summary>
public sealed record RenditionResponse(
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("width")] int Width,
    [property: JsonPropertyName("height")] int Height);

/// <summary>Signed master playlist URL for a ready video.</summary>
public sealed record StreamResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("playlist_url")] string PlaylistUrl,
    [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAt);

/// <summary>Body returned with a 409 while a video is not ready to stream.</summary>
public sealed record StreamUnavailableResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("state")] string State);
