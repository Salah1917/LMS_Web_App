using System.Text.Json.Serialization;

namespace Lms.SharedKernel.Common;

/// <summary>
/// Generic paginated result wrapper.
/// </summary>
/// <typeparam name="T">Type of items in the page.</typeparam>
public sealed record PagedResult<T>(
    [property: JsonPropertyName("items")] IReadOnlyList<T> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("total_count")] int TotalCount,
    [property: JsonPropertyName("total_pages")] int TotalPages);