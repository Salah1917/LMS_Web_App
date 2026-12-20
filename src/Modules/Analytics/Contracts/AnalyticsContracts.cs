using System.Text.Json.Serialization;

namespace Lms.Modules.Analytics.Contracts;

/// <summary>Instructor analytics overview: totals and 30-day enrollment trend.</summary>
public sealed record InstructorOverviewResponse(
    [property: JsonPropertyName("total_students")] int TotalStudents,
    [property: JsonPropertyName("total_courses")] int TotalCourses,
    [property: JsonPropertyName("total_revenue")] decimal TotalRevenue,
    [property: JsonPropertyName("platform_fees")] decimal PlatformFees,
    [property: JsonPropertyName("average_rating")] double AverageRating,
    [property: JsonPropertyName("enrollment_trend")] IReadOnlyList<DailyEnrollmentTrend> EnrollmentTrend);

/// <summary>One day in a 30-day enrollment trend.</summary>
public sealed record DailyEnrollmentTrend(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("enrollments")] int Enrollments);

/// <summary>Course analytics for a date range.</summary>
public sealed record CourseAnalyticsResponse(
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("total_enrollments")] int TotalEnrollments,
    [property: JsonPropertyName("total_completions")] int TotalCompletions,
    [property: JsonPropertyName("completion_rate")] double CompletionRate,
    [property: JsonPropertyName("average_progress")] double AverageProgress,
    [property: JsonPropertyName("total_revenue")] decimal TotalRevenue,
    [property: JsonPropertyName("net_revenue")] decimal NetRevenue,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("enrollments_per_day")] IReadOnlyList<DailyEnrollmentTrend> EnrollmentsPerDay,
    [property: JsonPropertyName("lesson_drop_off")] IReadOnlyList<LessonDropOff> LessonDropOff,
    [property: JsonPropertyName("rating_distribution")] IReadOnlyList<RatingBucket> RatingDistribution);

/// <summary>Lesson drop-off entry.</summary>
public sealed record LessonDropOff(
    [property: JsonPropertyName("lesson_id")] Guid LessonId,
    [property: JsonPropertyName("started_count")] int StartedCount,
    [property: JsonPropertyName("completed_count")] int CompletedCount,
    [property: JsonPropertyName("drop_off_rate")] double DropOffRate);

/// <summary>Rating bucket entry.</summary>
public sealed record RatingBucket(
    [property: JsonPropertyName("rating")] int Rating,
    [property: JsonPropertyName("count")] int Count);

/// <summary>Student list entry (default: name/avatar/progress/activity, no email).</summary>
public sealed record StudentSummary(
    [property: JsonPropertyName("user_id")] Guid UserId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("avatar_url")] string? AvatarUrl,
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("progress_percent")] double ProgressPercent,
    [property: JsonPropertyName("last_active_at")] DateTimeOffset? LastActiveAt);

/// <summary>Paginated student list.</summary>
public sealed record StudentListResponse(
    IReadOnlyList<StudentSummary> Data,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>Admin platform stats.</summary>
public sealed record AdminPlatformStatsResponse(
    [property: JsonPropertyName("total_users")] int TotalUsers,
    [property: JsonPropertyName("active_students_30d")] int ActiveStudents30d,
    [property: JsonPropertyName("published_courses")] int PublishedCourses,
    [property: JsonPropertyName("total_revenue")] decimal TotalRevenue,
    [property: JsonPropertyName("platform_fees")] decimal PlatformFees,
    [property: JsonPropertyName("top_courses")] IReadOnlyList<TopCourse> TopCourses,
    [property: JsonPropertyName("top_instructors")] IReadOnlyList<TopInstructor> TopInstructors);

/// <summary>Top course by enrollments/revenue.</summary>
public sealed record TopCourse(
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("enrollments")] int Enrollments,
    [property: JsonPropertyName("revenue")] decimal Revenue);

/// <summary>Top instructor by revenue/students.</summary>
public sealed record TopInstructor(
    [property: JsonPropertyName("instructor_id")] Guid InstructorId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("students")] int Students,
    [property: JsonPropertyName("revenue")] decimal Revenue);
