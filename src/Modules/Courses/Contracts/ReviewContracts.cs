using System.Text.Json.Serialization;

namespace Lms.Modules.Courses.Contracts;

/// <summary>
/// Review response for list views.
/// </summary>
public sealed record ReviewResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("student")] StudentSummaryResponse Student,
    [property: JsonPropertyName("rating")] int Rating,
    [property: JsonPropertyName("comment")] string? Comment,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updated_at")] DateTimeOffset UpdatedAt);

/// <summary>
/// Student summary for review responses.
/// </summary>
public sealed record StudentSummaryResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("avatar_url")] string? AvatarUrl);

/// <summary>
/// Rating distribution for a course.
/// </summary>
public sealed record RatingDistributionResponse(
    [property: JsonPropertyName("1")] int OneStar,
    [property: JsonPropertyName("2")] int TwoStar,
    [property: JsonPropertyName("3")] int ThreeStar,
    [property: JsonPropertyName("4")] int FourStar,
    [property: JsonPropertyName("5")] int FiveStar);

/// <summary>
/// Paginated reviews response with rating distribution.
/// </summary>
public sealed record ReviewsListResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<ReviewResponse> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("total_count")] int TotalCount,
    [property: JsonPropertyName("total_pages")] int TotalPages,
    [property: JsonPropertyName("rating_distribution")] RatingDistributionResponse RatingDistribution,
    [property: JsonPropertyName("average_rating")] decimal AverageRating,
    [property: JsonPropertyName("rating_count")] int RatingCount);

/// <summary>
/// Request to create a review.
/// </summary>
public sealed record CreateReviewRequest(
    [property: JsonPropertyName("rating")] int Rating,
    [property: JsonPropertyName("comment")] string? Comment);

/// <summary>
/// Request to update a review.
/// </summary>
public sealed record UpdateReviewRequest(
    [property: JsonPropertyName("rating")] int Rating,
    [property: JsonPropertyName("comment")] string? Comment);