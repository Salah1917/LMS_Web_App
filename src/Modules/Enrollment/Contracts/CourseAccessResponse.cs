using System.Text.Json.Serialization;

namespace Lms.Modules.Enrollment.Contracts;

/// <summary>Result of a course access guard check.</summary>
public sealed record CourseAccessResponse(
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("allowed")] bool Allowed);
