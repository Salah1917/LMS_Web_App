using System.Text.Json.Serialization;

namespace Lms.Modules.Courses.Contracts;

/// <summary>
/// Response for a lesson preview (signed streaming URL).
/// </summary>
public sealed record LessonPreviewResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("duration_seconds")] int DurationSeconds,
    [property: JsonPropertyName("streaming_url")] string StreamingUrl,
    [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAt);