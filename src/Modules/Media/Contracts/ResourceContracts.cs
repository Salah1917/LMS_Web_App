using System.Text.Json.Serialization;

namespace Lms.Modules.Media.Contracts;

/// <summary>A lesson resource with a short-lived signed download URL.</summary>
public sealed record ResourceResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("file_name")] string FileName,
    [property: JsonPropertyName("content_type")] string ContentType,
    [property: JsonPropertyName("size_bytes")] long SizeBytes,
    [property: JsonPropertyName("download_url")] string DownloadUrl,
    [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAt,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);
