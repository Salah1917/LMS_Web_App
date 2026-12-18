using System.Text.Json.Serialization;

namespace Lms.Modules.Progress.Contracts;

/// <summary>Position payload for <c>PUT /api/lessons/{id}/position</c>.</summary>
public sealed record UpdatePositionRequest(
    [property: JsonPropertyName("position_seconds")] double PositionSeconds);

/// <summary>Result of completing or un-completing a lesson.</summary>
public sealed record LessonCompletionResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("completed")] bool Completed,
    [property: JsonPropertyName("course_progress_percent")] decimal CourseProgressPercent,
    [property: JsonPropertyName("completed_at")] DateTimeOffset? CompletedAt);

/// <summary>Position after an update (used by the facade; the HTTP endpoint returns 204).</summary>
public sealed record UpdatePositionResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("position_seconds")] double PositionSeconds,
    [property: JsonPropertyName("completed")] bool Completed);

/// <summary>One quiz result for a course.</summary>
public sealed record QuizResultResponse(
    [property: JsonPropertyName("quiz_id")] Guid QuizId,
    [property: JsonPropertyName("lesson_id")] Guid? LessonId,
    [property: JsonPropertyName("score")] int Score,
    [property: JsonPropertyName("max_score")] int MaxScore,
    [property: JsonPropertyName("completed_at")] DateTimeOffset CompletedAt);

/// <summary>Course progress detail returned by <c>GET /api/courses/{id}/progress</c>.</summary>
public sealed record CourseProgressResponse(
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("progress_percent")] decimal ProgressPercent,
    [property: JsonPropertyName("completed_lesson_ids")] IReadOnlyList<Guid> CompletedLessonIds,
    [property: JsonPropertyName("quiz_results")] IReadOnlyList<QuizResultResponse> QuizResults,
    [property: JsonPropertyName("certificate_id")] Guid? CertificateId,
    [property: JsonPropertyName("last_activity_at")] DateTimeOffset LastActivityAt);

/// <summary>Resume payload returned by <c>GET /api/courses/{id}/continue</c>.</summary>
public sealed record ContinueCourseResponse(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("position_seconds")] double PositionSeconds);

/// <summary>Batched progress entry per course, used by <see cref="IProgressApi"/>.</summary>
public sealed record CourseProgressBatchEntry(
    Guid CourseId,
    decimal Percent,
    Guid? LastLessonId,
    DateTimeOffset LastActivityAt,
    DateTimeOffset? CompletedAt);