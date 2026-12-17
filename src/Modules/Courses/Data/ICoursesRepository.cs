using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Domain;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Courses.Data;

/// <summary>
/// Repository interface for Courses module persistence.
/// </summary>
public interface ICoursesRepository
{
    // Course
    Task<Course?> FindCourseByIdAsync(Guid courseId, bool includeSections = false, bool includeCategory = false, CancellationToken cancellationToken = default);
    Task<Course?> FindCourseBySlugAsync(string slug, bool includeSections = false, bool includeCategory = false, CancellationToken cancellationToken = default);
    Task<Course?> FindCourseByIdForInstructorAsync(Guid courseId, Guid instructorId, bool includeSections = false, CancellationToken cancellationToken = default);
    Task AddCourseAsync(Course course, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<CourseSummaryResponse>>> SearchCoursesAsync(
        string? query,
        Guid? categoryId,
        string? level,
        decimal? minPrice,
        decimal? maxPrice,
        string? language,
        decimal? minRating,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InstructorCourseResponse>> GetInstructorCoursesAsync(Guid instructorId, CancellationToken cancellationToken = default);

    // Section
    Task<Section?> FindSectionAsync(Guid sectionId, CancellationToken cancellationToken = default);
    Task<Section?> FindSectionWithCourseAsync(Guid sectionId, CancellationToken cancellationToken = default);

    // Lesson
    Task<Lesson?> FindLessonAsync(Guid lessonId, CancellationToken cancellationToken = default);
    Task<Lesson?> FindLessonWithCourseAsync(Guid lessonId, CancellationToken cancellationToken = default);

    // Category
    Task<Category?> FindCategoryByIdAsync(Guid categoryId, bool includeChildren = false, CancellationToken cancellationToken = default);
    Task<Category?> FindCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> GetRootCategoriesAsync(bool includeChildren = true, CancellationToken cancellationToken = default);
    Task AddCategoryAsync(Category category, CancellationToken cancellationToken = default);
    Task<bool> CategoryHasCoursesAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, Guid? excludeCourseId = null, CancellationToken cancellationToken = default);
    Task RemoveCategoryAsync(Category category, CancellationToken cancellationToken = default);

    // Review
    Task<Review?> FindReviewAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task<Review?> FindReviewByCourseAndStudentAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<ReviewResponse>>> GetCourseReviewsAsync(
        Guid courseId,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<RatingDistributionResponse> GetRatingDistributionAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task AddReviewAsync(Review review, CancellationToken cancellationToken = default);
    Task RemoveReviewAsync(Review review, CancellationToken cancellationToken = default);

    // Student enrollment check (via Enrollment module interface - we'll use a callback pattern)
    Task<bool> IsStudentEnrolledAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);
    Task<decimal> GetStudentProgressAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}