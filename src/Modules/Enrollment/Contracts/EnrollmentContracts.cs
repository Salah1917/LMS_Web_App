using System.Text.Json.Serialization;

namespace Lms.Modules.Enrollment.Contracts;

/// <summary>Result of enrolling in a course.</summary>
public sealed record EnrollCourseResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("user_id")] Guid UserId,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("enrolled_at")] DateTimeOffset EnrolledAt,
    [property: JsonPropertyName("is_instructor_self_enrollment")] bool IsInstructorSelfEnrollment,
    [property: JsonPropertyName("counts_for_statistics")] bool CountsForStatistics);

/// <summary>One item in the learner's My Learning list.</summary>
public sealed record MyEnrollmentResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("course_title")] string CourseTitle,
    [property: JsonPropertyName("course_slug")] string? CourseSlug,
    [property: JsonPropertyName("course_thumbnail_url")] string? CourseThumbnailUrl,
    [property: JsonPropertyName("instructor_id")] Guid InstructorId,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("enrolled_at")] DateTimeOffset EnrolledAt,
    [property: JsonPropertyName("progress_percent")] decimal ProgressPercent,
    [property: JsonPropertyName("last_lesson_id")] Guid? LastLessonId,
    [property: JsonPropertyName("last_activity_at")] DateTimeOffset LastActivityAt,
    [property: JsonPropertyName("completed_at")] DateTimeOffset? CompletedAt);

/// <summary>Optional reason supplied with a refund request.</summary>
public sealed record RefundRequestRequest(
    [property: JsonPropertyName("reason")] string? Reason);

/// <summary>Result of a refund request against the payment abstraction.</summary>
public sealed record RefundRequestResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("enrollment_id")] Guid EnrollmentId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("reason")] string? Reason,
    [property: JsonPropertyName("refund_id")] string? RefundId,
    [property: JsonPropertyName("requested_at")] DateTimeOffset RequestedAt);
