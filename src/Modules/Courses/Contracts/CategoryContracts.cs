using System.Text.Json.Serialization;

namespace Lms.Modules.Courses.Contracts;

/// <summary>
/// Category response for tree views.
/// </summary>
public sealed record CategoryResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("slug")] string Slug,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("parent_id")] Guid? ParentId,
    [property: JsonPropertyName("sort_order")] int SortOrder,
    [property: JsonPropertyName("course_count")] int CourseCount,
    [property: JsonPropertyName("children")] IReadOnlyList<CategoryResponse> Children);

/// <summary>
/// Request to create a category (admin).
/// </summary>
public sealed record CreateCategoryRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("parent_id")] Guid? ParentId,
    [property: JsonPropertyName("sort_order")] int SortOrder);

/// <summary>
/// Request to update a category (admin).
/// </summary>
public sealed record UpdateCategoryRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("sort_order")] int SortOrder);