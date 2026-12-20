using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Courses.Controllers;

/// <summary>
/// Category endpoints (public browse + admin CRUD).
/// </summary>
[ApiController]
public sealed class CategoriesController(ICoursesApi courses) : ControllerBase
{
    private readonly ICoursesApi _courses = courses;

    /// <summary>
    /// Get all categories as a tree (public).
    /// </summary>
    [HttpGet("api/categories")]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetCategories(
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.GetCategoriesAsync(cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Create a category (admin).
    /// </summary>
    [HttpPost("api/admin/categories")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CategoryResponse>> CreateCategory(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.CreateCategoryAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetCategories), new { }, result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Update a category (admin).
    /// </summary>
    [HttpPut("api/admin/categories/{categoryId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CategoryResponse>> UpdateCategory(
        Guid categoryId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.UpdateCategoryAsync(categoryId, request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Delete a category (admin).
    /// </summary>
    [HttpDelete("api/admin/categories/{categoryId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> DeleteCategory(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.DeleteCategoryAsync(categoryId, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    private static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}