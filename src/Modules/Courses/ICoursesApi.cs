using Lms.Modules.Courses.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Courses;

/// <summary>
/// Public facade for the Courses module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay private.
/// </summary>
public interface ICoursesApi
{
    // Public browse & search
    Task<Result<CourseListResponse>> SearchCoursesAsync(
        CourseSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<CourseDetailsResponse>> GetCourseAsync(
        string slug,
        Guid? currentUserId,
        CancellationToken cancellationToken = default);

    Task<Result<LessonPreviewResponse>> GetLessonPreviewAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default);

    // Public categories
    Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(
        CancellationToken cancellationToken = default);

    // Public reviews
    Task<Result<ReviewsListResponse>> GetCourseReviewsAsync(
        Guid courseId,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    // Instructor authoring
    Task<Result<CourseDetailsResponse>> CreateCourseAsync(
        Guid instructorId,
        CreateCourseRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<CourseDetailsResponse>> UpdateCourseAsync(
        Guid courseId,
        Guid instructorId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<InstructorCourseResponse>>> GetInstructorCoursesAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<Result<SectionResponse>> AddSectionAsync(
        Guid courseId,
        Guid instructorId,
        CreateSectionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<SectionResponse>> UpdateSectionAsync(
        Guid sectionId,
        Guid instructorId,
        UpdateSectionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteSectionAsync(
        Guid sectionId,
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<Result<LessonResponse>> AddLessonAsync(
        Guid courseId,
        Guid sectionId,
        Guid instructorId,
        CreateLessonRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<LessonResponse>> UpdateLessonAsync(
        Guid lessonId,
        Guid instructorId,
        UpdateLessonRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteLessonAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<Result> ReorderSectionsAsync(
        Guid courseId,
        Guid instructorId,
        ReorderRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ReorderLessonsAsync(
        Guid sectionId,
        Guid instructorId,
        ReorderRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> PublishCourseAsync(
        Guid courseId,
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<Result> UnpublishCourseAsync(
        Guid courseId,
        Guid instructorId,
        CancellationToken cancellationToken = default);

    // Admin categories
    Task<Result<CategoryResponse>> CreateCategoryAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<CategoryResponse>> UpdateCategoryAsync(
        Guid categoryId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteCategoryAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);

    // Reviews (student)
    Task<Result<ReviewResponse>> CreateReviewAsync(
        Guid courseId,
        Guid studentId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ReviewResponse>> UpdateReviewAsync(
        Guid reviewId,
        Guid studentId,
        UpdateReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteReviewAsync(
        Guid reviewId,
        Guid studentId,
        CancellationToken cancellationToken = default);

    // Admin force unpublish
    Task<Result> ForceUnpublishCourseAsync(
        Guid courseId,
        Guid adminId,
        string reason,
        CancellationToken cancellationToken = default);
}