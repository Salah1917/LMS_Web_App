using System.Text.Json.Serialization;

namespace Lms.Modules.Courses.Contracts;

/// <summary>
/// Query parameters for course search and filtering.
/// </summary>
public sealed record CourseSearchRequest
{
    [JsonPropertyName("q")]
    public string? Query { get; init; }

    [JsonPropertyName("category")]
    public string? Category { get; init; }

    [JsonPropertyName("level")]
    public string? Level { get; init; }

    [JsonPropertyName("min_price")]
    public decimal? MinPrice { get; init; }

    [JsonPropertyName("max_price")]
    public decimal? MaxPrice { get; init; }

    [JsonPropertyName("language")]
    public string? Language { get; init; }

    [JsonPropertyName("min_rating")]
    public decimal? MinRating { get; init; }

    [JsonPropertyName("sort")]
    public string? Sort { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; } = 1;

    [JsonPropertyName("per_page")]
    public int PerPage { get; init; } = 20;
}

/// <summary>
/// Course list response with pagination.
/// </summary>
public sealed record CourseListResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<CourseSummaryResponse> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("total_count")] int TotalCount,
    [property: JsonPropertyName("total_pages")] int TotalPages);