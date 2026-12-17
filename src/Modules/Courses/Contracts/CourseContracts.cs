using System.Text.Json.Serialization;

namespace Lms.Modules.Courses.Contracts;

/// <summary>
/// Course summary for list/search responses.
/// </summary>
public sealed record CourseSummaryResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("slug")] string Slug,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("subtitle")] string? Subtitle,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl,
    [property: JsonPropertyName("instructor")] InstructorSummaryResponse Instructor,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("avg_rating")] decimal AverageRating,
    [property: JsonPropertyName("rating_count")] int RatingCount,
    [property: JsonPropertyName("student_count")] int StudentCount,
    [property: JsonPropertyName("level")] string Level,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("category")] CategorySummaryResponse Category);

/// <summary>
/// Instructor summary for course responses.
/// </summary>
public sealed record InstructorSummaryResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("avatar_url")] string? AvatarUrl);

/// <summary>
/// Category summary for course responses.
/// </summary>
public sealed record CategorySummaryResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("slug")] string Slug);

/// <summary>
/// Course details for single course response.
/// </summary>
public sealed record CourseDetailsResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("slug")] string Slug,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("subtitle")] string? Subtitle,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl,
    [property: JsonPropertyName("instructor")] InstructorSummaryResponse Instructor,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("avg_rating")] decimal AverageRating,
    [property: JsonPropertyName("rating_count")] int RatingCount,
    [property: JsonPropertyName("student_count")] int StudentCount,
    [property: JsonPropertyName("level")] string Level,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("category")] CategorySummaryResponse Category,
    [property: JsonPropertyName("learning_outcomes")] IReadOnlyList<string> LearningOutcomes,
    [property: JsonPropertyName("requirements")] IReadOnlyList<string> Requirements,
    [property: JsonPropertyName("tags")] IReadOnlyList<string> Tags,
    [property: JsonPropertyName("total_duration_seconds")] int TotalDurationSeconds,
    [property: JsonPropertyName("sections")] IReadOnlyList<SectionResponse> Sections,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("published_at")] DateTimeOffset? PublishedAt,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updated_at")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("is_enrolled")] bool? IsEnrolled,
    [property: JsonPropertyName("progress_percent")] decimal? ProgressPercent);

/// <summary>
/// Section with lessons for course details.
/// </summary>
public sealed record SectionResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("sort_order")] int SortOrder,
    [property: JsonPropertyName("lessons")] IReadOnlyList<LessonResponse> Lessons);

/// <summary>
/// Lesson response for course curriculum.
/// </summary>
public sealed record LessonResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("duration_seconds")] int DurationSeconds,
    [property: JsonPropertyName("is_preview")] bool IsPreview,
    [property: JsonPropertyName("video_state")] string? VideoState);

/// <summary>
/// Request to create a new course (instructor).
/// </summary>
public sealed record CreateCourseRequest(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("subtitle")] string? Subtitle,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("category_id")] Guid CategoryId,
    [property: JsonPropertyName("level")] string Level,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl,
    [property: JsonPropertyName("tags")] IReadOnlyList<string>? Tags,
    [property: JsonPropertyName("learning_outcomes")] IReadOnlyList<string>? LearningOutcomes,
    [property: JsonPropertyName("requirements")] IReadOnlyList<string>? Requirements);

/// <summary>
/// Request to update a course (instructor).
/// </summary>
public sealed record UpdateCourseRequest(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("subtitle")] string? Subtitle,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("category_id")] Guid CategoryId,
    [property: JsonPropertyName("level")] string Level,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl,
    [property: JsonPropertyName("tags")] IReadOnlyList<string>? Tags,
    [property: JsonPropertyName("learning_outcomes")] IReadOnlyList<string>? LearningOutcomes,
    [property: JsonPropertyName("requirements")] IReadOnlyList<string>? Requirements);

/// <summary>
/// Request to create a section.
/// </summary>
public sealed record CreateSectionRequest(
    [property: JsonPropertyName("title")] string Title);

/// <summary>
/// Request to update a section.
/// </summary>
public sealed record UpdateSectionRequest(
    [property: JsonPropertyName("title")] string Title);

/// <summary>
/// Request to create a lesson.
/// </summary>
public sealed record CreateLessonRequest(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("duration_seconds")] int DurationSeconds,
    [property: JsonPropertyName("is_preview")] bool IsPreview,
    [property: JsonPropertyName("content")] string? Content,
    [property: JsonPropertyName("quiz_id")] Guid? QuizId);

/// <summary>
/// Request to update a lesson.
/// </summary>
public sealed record UpdateLessonRequest(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("duration_seconds")] int DurationSeconds,
    [property: JsonPropertyName("is_preview")] bool IsPreview,
    [property: JsonPropertyName("content")] string? Content,
    [property: JsonPropertyName("quiz_id")] Guid? QuizId);

/// <summary>
/// Request to reorder sections or lessons.
/// </summary>
public sealed record ReorderRequest(
    [property: JsonPropertyName("ids")] IReadOnlyList<Guid> Ids);

/// <summary>
/// Instructor's course list item.
/// </summary>
public sealed record InstructorCourseResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("slug")] string Slug,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("student_count")] int StudentCount,
    [property: JsonPropertyName("avg_rating")] decimal AverageRating,
    [property: JsonPropertyName("total_duration_seconds")] int TotalDurationSeconds,
    [property: JsonPropertyName("published_at")] DateTimeOffset? PublishedAt,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updated_at")] DateTimeOffset UpdatedAt);