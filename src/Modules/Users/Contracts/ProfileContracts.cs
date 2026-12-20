using System.Text.Json.Serialization;

namespace Lms.Modules.Users.Contracts;

/// <summary>
/// Own profile representation returned by <c>GET/PUT /api/users/me</c>. It
/// intentionally never includes credentials or Auth-internal state.
/// </summary>
public sealed record UserProfileResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("roles")] IReadOnlyList<string> Roles,
    [property: JsonPropertyName("avatar_url")] string? AvatarUrl,
    [property: JsonPropertyName("bio")] string? Bio,
    [property: JsonPropertyName("headline")] string? Headline,
    [property: JsonPropertyName("social_links")] Dictionary<string, string> SocialLinks,
    [property: JsonPropertyName("phone")] string? Phone,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);

/// <summary>
/// Partial profile update. Omitted optional properties are left unchanged; an
/// explicit <c>email</c> property is rejected by the application layer.
/// </summary>
public sealed class UpdateProfileRequest
{
    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("full_name")]
    public string? FullName { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("avatar_url")]
    public string? AvatarUrl { get; set; }

    [JsonPropertyName("bio")]
    public string? Bio { get; set; }

    [JsonPropertyName("headline")]
    public string? Headline { get; set; }

    [JsonPropertyName("social_links")]
    public Dictionary<string, string>? SocialLinks { get; set; }
}

public sealed record PublicCourseSummary(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("slug")] string Slug,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl);

/// <summary>
/// Public instructor profile. Email and phone are never part of this contract.
/// Course/student/rating summaries default to zero until the Courses,
/// Enrollment and Analytics modules populate them.
/// </summary>
public sealed record PublicInstructorResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("headline")] string? Headline,
    [property: JsonPropertyName("bio")] string? Bio,
    [property: JsonPropertyName("avatar_url")] string? AvatarUrl,
    [property: JsonPropertyName("course_count")] int CourseCount,
    [property: JsonPropertyName("student_count")] int StudentCount,
    [property: JsonPropertyName("avg_rating")] decimal AverageRating,
    [property: JsonPropertyName("courses")] IReadOnlyList<PublicCourseSummary> Courses);