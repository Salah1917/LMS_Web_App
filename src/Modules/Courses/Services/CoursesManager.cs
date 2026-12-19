using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Data;
using Lms.Modules.Courses.Domain;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Courses.Services;

public sealed class CoursesManager : ICoursesApi
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const decimal MaxCoursePrice = 10_000m;

    private readonly ICoursesRepository _repository;
    private readonly IClock _clock;
    private readonly ILogger<CoursesManager> _logger;

    public CoursesManager(ICoursesRepository repository, IClock clock, ILogger<CoursesManager> logger)
    {
        _repository = repository;
        _clock = clock;
        _logger = logger;
    }

    // ==================== Public Browse & Search ====================

    public async Task<Result<CourseListResponse>> SearchCoursesAsync(
        CourseSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PerPage <= 0 ? DefaultPageSize : Math.Min(request.PerPage, MaxPageSize);

        var result = await _repository.SearchCoursesAsync(
            request.Query,
            request.Category is not null ? Guid.TryParse(request.Category, out var catId) ? catId : null : null,
            request.Level,
            request.MinPrice,
            request.MaxPrice,
            request.Language,
            request.MinRating,
            request.Sort,
            page,
            pageSize,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return Fail<CourseListResponse>(result.Error!.Code, result.Error.Description, result.Error.Type);
        }

        var paged = result.Value;
        _logger.LogDebug("Course search returned {Count} courses (page {Page}/{PageSize})", paged.Items.Count, paged.Page, paged.PageSize);
        return Result<CourseListResponse>.Success(new CourseListResponse(
            paged.Items,
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages));
    }

    public async Task<Result<CourseDetailsResponse>> GetCourseAsync(
        string slug,
        Guid? currentUserId,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseBySlugAsync(slug, includeSections: true, includeCategory: true, cancellationToken);
        if (course is null)
        {
            return Fail<CourseDetailsResponse>("course_not_found", "Course not found.", ErrorType.NotFound);
        }

        var canView = course.Status == CourseStatus.Published;
        if (!canView && currentUserId.HasValue)
        {
            canView = course.InstructorId == currentUserId.Value;
        }

        if (!canView)
        {
            return Fail<CourseDetailsResponse>("course_not_found", "Course not found.", ErrorType.NotFound);
        }

        bool? isEnrolled = null;
        decimal? progressPercent = null;

        if (currentUserId.HasValue && currentUserId.Value != course.InstructorId)
        {
            isEnrolled = await _repository.IsStudentEnrolledAsync(course.Id, currentUserId.Value, cancellationToken);
            if (isEnrolled.Value)
            {
                progressPercent = await _repository.GetStudentProgressAsync(course.Id, currentUserId.Value, cancellationToken);
            }
        }

        var response = MapCourseDetails(course, isEnrolled, progressPercent);
        return Result<CourseDetailsResponse>.Success(response);
    }

    public async Task<Result<LessonPreviewResponse>> GetLessonPreviewAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var lesson = await _repository.FindLessonAsync(lessonId, cancellationToken);
        if (lesson is null || lesson.IsDeleted)
        {
            return Fail<LessonPreviewResponse>("lesson_not_found", "Lesson not found.", ErrorType.NotFound);
        }

        if (!lesson.IsPreview)
        {
            return Fail<LessonPreviewResponse>("not_preview", "This lesson is not available for preview.", ErrorType.Forbidden);
        }

        if (lesson.Type != LessonType.Video || string.IsNullOrEmpty(lesson.VideoUrl))
        {
            return Fail<LessonPreviewResponse>("no_preview_url", "Preview URL not available.", ErrorType.NotFound);
        }

        var response = new LessonPreviewResponse(
            lesson.Id,
            lesson.Title,
            lesson.Type.ToString(),
            lesson.DurationSeconds,
            lesson.VideoUrl!,
            _clock.UtcNow.AddHours(1));

        return Result<LessonPreviewResponse>.Success(response);
    }

    // ==================== Public Categories ====================

    public async Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        var categories = await _repository.GetRootCategoriesAsync(includeChildren: true, cancellationToken);
        var response = categories.Select(MapCategoryTree).ToList();
        return Result<IReadOnlyList<CategoryResponse>>.Success(response);
    }

    // ==================== Public Reviews ====================

    public async Task<Result<ReviewsListResponse>> GetCourseReviewsAsync(
        Guid courseId,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await _repository.GetCourseReviewsAsync(courseId, sort, page, pageSize, cancellationToken);
        if (!result.IsSuccess)
        {
            return Fail<ReviewsListResponse>(result.Error!.Code, result.Error.Description, result.Error.Type);
        }

        var paged = result.Value;
        var distribution = await _repository.GetRatingDistributionAsync(courseId, cancellationToken);

        var course = await _repository.FindCourseByIdAsync(courseId, cancellationToken: cancellationToken);
        var avgRating = course?.AverageRating ?? 0m;
        var ratingCount = course?.RatingCount ?? 0;

        var response = new ReviewsListResponse(
            paged.Items,
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            distribution,
            avgRating,
            ratingCount);

        return Result<ReviewsListResponse>.Success(response);
    }

    // ==================== Instructor Authoring ====================

    public async Task<Result<CourseDetailsResponse>> CreateCourseAsync(
        Guid instructorId,
        CreateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await _repository.FindCategoryByIdAsync(request.CategoryId, cancellationToken: cancellationToken);
        if (category is null)
        {
            return Fail<CourseDetailsResponse>("category_not_found", "Category not found.", ErrorType.NotFound);
        }

        var slugResult = Slug.Create(request.Title);
        if (!slugResult.IsSuccess)
        {
            return Fail<CourseDetailsResponse>(slugResult.Error!.Code, slugResult.Error.Description, slugResult.Error.Type);
        }

        if (await _repository.SlugExistsAsync(slugResult.Value.Value, cancellationToken: cancellationToken))
        {
            var uniqueSlug = Slug.CreateUnsafe($"{slugResult.Value.Value}-{Guid.NewGuid().ToString("N")[..8]}");
            slugResult = Result<Slug>.Success(uniqueSlug);
        }

        var priceResult = Money.FromMajorUnits(request.Price);
        if (!priceResult.IsSuccess)
        {
            return Fail<CourseDetailsResponse>(priceResult.Error!.Code, priceResult.Error.Description, priceResult.Error.Type);
        }

        if (request.Price > MaxCoursePrice)
        {
            return Fail<CourseDetailsResponse>("price_too_high", $"Price cannot exceed {MaxCoursePrice:C}.", ErrorType.Validation);
        }

        var courseResult = Course.Create(
            instructorId,
            request.CategoryId,
            request.Title,
            request.Subtitle,
            request.Description,
            priceResult.Value,
            request.Language,
            request.Level,
            slugResult.Value,
            _clock,
            request.Tags,
            request.LearningOutcomes,
            request.Requirements);

        if (!courseResult.IsSuccess)
        {
            return Fail<CourseDetailsResponse>(courseResult.Error!.Code, courseResult.Error.Description, courseResult.Error.Type);
        }

        var course = courseResult.Value;
        await _repository.AddCourseAsync(course, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapCourseDetails(course);
        return Result<CourseDetailsResponse>.Success(response);
    }

    public async Task<Result<CourseDetailsResponse>> UpdateCourseAsync(
        Guid courseId,
        Guid instructorId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseByIdForInstructorAsync(courseId, instructorId, true, cancellationToken);
        if (course is null)
        {
            return Fail<CourseDetailsResponse>("course_not_found", "Course not found or access denied.", ErrorType.NotFound);
        }

        var category = await _repository.FindCategoryByIdAsync(request.CategoryId, cancellationToken: cancellationToken);
        if (category is null)
        {
            return Fail<CourseDetailsResponse>("category_not_found", "Category not found.", ErrorType.NotFound);
        }

        var priceResult = Money.FromMajorUnits(request.Price);
        if (!priceResult.IsSuccess)
        {
            return Fail<CourseDetailsResponse>(priceResult.Error!.Code, priceResult.Error.Description, priceResult.Error.Type);
        }

        if (request.Price > MaxCoursePrice)
        {
            return Fail<CourseDetailsResponse>("price_too_high", $"Price cannot exceed {MaxCoursePrice:C}.", ErrorType.Validation);
        }

        var updateResult = course.UpdateDetails(
            request.Title,
            request.Subtitle,
            request.Description,
            priceResult.Value,
            request.Language,
            request.Level,
            request.CategoryId,
            request.ThumbnailUrl,
            request.Tags,
            request.LearningOutcomes,
            request.Requirements,
            _clock);

        if (!updateResult.IsSuccess)
        {
            return Fail<CourseDetailsResponse>(updateResult.Error!.Code, updateResult.Error.Description, updateResult.Error.Type);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapCourseDetails(course);
        return Result<CourseDetailsResponse>.Success(response);
    }

    public async Task<Result<IReadOnlyList<InstructorCourseResponse>>> GetInstructorCoursesAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var courses = await _repository.GetInstructorCoursesAsync(instructorId, cancellationToken);
        return Result<IReadOnlyList<InstructorCourseResponse>>.Success(courses);
    }

    public async Task<Result<SectionResponse>> AddSectionAsync(
        Guid courseId,
        Guid instructorId,
        CreateSectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseByIdForInstructorAsync(courseId, instructorId, includeSections: true, cancellationToken);
        if (course is null)
        {
            return Fail<SectionResponse>("course_not_found", "Course not found or access denied.", ErrorType.NotFound);
        }

        var sectionResult = course.AddSection(request.Title, _clock);
        if (!sectionResult.IsSuccess)
        {
            return Fail<SectionResponse>(sectionResult.Error!.Code, sectionResult.Error.Description, sectionResult.Error.Type);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapSection(sectionResult.Value);
        return Result<SectionResponse>.Success(response);
    }

    public async Task<Result<SectionResponse>> UpdateSectionAsync(
        Guid sectionId,
        Guid instructorId,
        UpdateSectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var section = await _repository.FindSectionWithCourseAsync(sectionId, cancellationToken);
        if (section is null || section.Course?.InstructorId != instructorId)
        {
            return Fail<SectionResponse>("section_not_found", "Section not found or access denied.", ErrorType.NotFound);
        }

        var result = section.UpdateTitle(request.Title);
        if (!result.IsSuccess)
        {
            return Fail<SectionResponse>(result.Error!.Code, result.Error.Description, result.Error.Type);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapSection(section);
        return Result<SectionResponse>.Success(response);
    }

    public async Task<Result> DeleteSectionAsync(
        Guid sectionId,
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var section = await _repository.FindSectionWithCourseAsync(sectionId, cancellationToken);
        if (section is null || section.Course?.InstructorId != instructorId)
        {
            return Fail("section_not_found", "Section not found or access denied.", ErrorType.NotFound);
        }

        section.SoftDelete();
        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<LessonResponse>> AddLessonAsync(
        Guid courseId,
        Guid sectionId,
        Guid instructorId,
        CreateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var section = await _repository.FindSectionWithCourseAsync(sectionId, cancellationToken);
        if (section is null || section.Course?.InstructorId != instructorId)
        {
            return Fail<LessonResponse>("section_not_found", "Section not found or access denied.", ErrorType.NotFound);
        }

        if (!Enum.TryParse<LessonType>(request.Type, true, out var lessonType))
        {
            return Fail<LessonResponse>("invalid_type", $"Invalid lesson type. Must be one of: {string.Join(", ", Enum.GetNames<LessonType>())}.", ErrorType.Validation);
        }

        var course = section.Course!;
        var lessonResult = course.AddLesson(
            sectionId,
            request.Title,
            lessonType,
            request.DurationSeconds,
            request.IsPreview,
            _clock);

        if (!lessonResult.IsSuccess)
        {
            return Fail<LessonResponse>(lessonResult.Error!.Code, lessonResult.Error.Description, lessonResult.Error.Type);
        }

        if (lessonType == LessonType.Article)
        {
            lessonResult.Value.Content = request.Content;
        }
        else if (lessonType == LessonType.Quiz)
        {
            if (!request.QuizId.HasValue)
            {
                return Fail<LessonResponse>("quiz_id_required", "Quiz lessons require a quiz ID.", ErrorType.Validation);
            }
            lessonResult.Value.QuizId = request.QuizId;
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapLesson(lessonResult.Value);
        return Result<LessonResponse>.Success(response);
    }

    public async Task<Result<LessonResponse>> UpdateLessonAsync(
        Guid lessonId,
        Guid instructorId,
        UpdateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var lesson = await _repository.FindLessonWithCourseAsync(lessonId, cancellationToken);
        if (lesson is null || lesson.Section?.Course?.InstructorId != instructorId)
        {
            return Fail<LessonResponse>("lesson_not_found", "Lesson not found or access denied.", ErrorType.NotFound);
        }

        if (!Enum.TryParse<LessonType>(request.Type, true, out var lessonType))
        {
            return Fail<LessonResponse>("invalid_type", $"Invalid lesson type. Must be one of: {string.Join(", ", Enum.GetNames<LessonType>())}.", ErrorType.Validation);
        }

        var result = lesson.UpdateDetails(
            request.Title,
            lessonType,
            request.DurationSeconds,
            request.IsPreview,
            _clock,
            request.Content,
            request.QuizId);

        if (!result.IsSuccess)
        {
            return Fail<LessonResponse>(result.Error!.Code, result.Error.Description, result.Error.Type);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapLesson(lesson);
        return Result<LessonResponse>.Success(response);
    }

    public async Task<Result> DeleteLessonAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var lesson = await _repository.FindLessonWithCourseAsync(lessonId, cancellationToken);
        if (lesson is null || lesson.Section?.Course?.InstructorId != instructorId)
        {
            return Fail("lesson_not_found", "Lesson not found or access denied.", ErrorType.NotFound);
        }

        lesson.SoftDelete();
        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ReorderSectionsAsync(
        Guid courseId,
        Guid instructorId,
        ReorderRequest request,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseByIdForInstructorAsync(courseId, instructorId, includeSections: true, cancellationToken);
        if (course is null)
        {
            return Fail("course_not_found", "Course not found or access denied.", ErrorType.NotFound);
        }

        var result = course.ReorderSections(request.Ids);
        if (!result.IsSuccess)
        {
            return result;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ReorderLessonsAsync(
        Guid sectionId,
        Guid instructorId,
        ReorderRequest request,
        CancellationToken cancellationToken = default)
    {
        var section = await _repository.FindSectionWithCourseAsync(sectionId, cancellationToken);
        if (section is null || section.Course?.InstructorId != instructorId)
        {
            return Fail("section_not_found", "Section not found or access denied.", ErrorType.NotFound);
        }

        var result = section.Course.ReorderLessons(sectionId, request.Ids);
        if (!result.IsSuccess)
        {
            return result;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> PublishCourseAsync(
        Guid courseId,
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseByIdForInstructorAsync(courseId, instructorId, includeSections: true, cancellationToken);
        if (course is null)
        {
            return Fail("course_not_found", "Course not found or access denied.", ErrorType.NotFound);
        }

        var result = course.Publish(_clock);
        if (!result.IsSuccess)
        {
            return result;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UnpublishCourseAsync(
        Guid courseId,
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseByIdForInstructorAsync(courseId, instructorId, true, cancellationToken);
        if (course is null)
        {
            return Fail("course_not_found", "Course not found or access denied.", ErrorType.NotFound);
        }

        var result = course.Unpublish(_clock);
        if (!result.IsSuccess)
        {
            return result;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // ==================== Admin Categories ====================

    public async Task<Result<CategoryResponse>> CreateCategoryAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        Category? parent = null;
        if (request.ParentId.HasValue)
        {
            parent = await _repository.FindCategoryByIdAsync(request.ParentId.Value, cancellationToken: cancellationToken);
            if (parent is null)
            {
                return Fail<CategoryResponse>("parent_not_found", "Parent category not found.", ErrorType.NotFound);
            }
        }

        var categoryResult = Category.Create(request.Name, request.Description, request.ParentId, request.SortOrder, _clock);
        if (!categoryResult.IsSuccess)
        {
            return Fail<CategoryResponse>(categoryResult.Error!.Code, categoryResult.Error.Description, categoryResult.Error.Type);
        }

        await _repository.AddCategoryAsync(categoryResult.Value, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapCategory(categoryResult.Value);
        return Result<CategoryResponse>.Success(response);
    }

    public async Task<Result<CategoryResponse>> UpdateCategoryAsync(
        Guid categoryId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await _repository.FindCategoryByIdAsync(categoryId, cancellationToken: cancellationToken);
        if (category is null)
        {
            return Fail<CategoryResponse>("category_not_found", "Category not found.", ErrorType.NotFound);
        }

        var result = category.Update(request.Name, request.Description, request.SortOrder);
        if (!result.IsSuccess)
        {
            return Fail<CategoryResponse>(result.Error!.Code, result.Error.Description, result.Error.Type);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = MapCategory(category);
        return Result<CategoryResponse>.Success(response);
    }

    public async Task<Result> DeleteCategoryAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        var category = await _repository.FindCategoryByIdAsync(categoryId, includeChildren: true, cancellationToken: cancellationToken);
        if (category is null)
        {
            return Fail("category_not_found", "Category not found.", ErrorType.NotFound);
        }

        if (await _repository.CategoryHasCoursesAsync(categoryId, cancellationToken))
        {
            return Fail("category_has_courses", "Cannot delete category with courses. Reassign courses first.", ErrorType.Conflict);
        }

        if (category.HasChildren())
        {
            return Fail("category_has_children", "Cannot delete category with subcategories. Delete subcategories first.", ErrorType.Conflict);
        }

        await _repository.RemoveCategoryAsync(category, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // ==================== Reviews (Student) ====================

    public async Task<Result<ReviewResponse>> CreateReviewAsync(
        Guid courseId,
        Guid studentId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var isEnrolled = await _repository.IsStudentEnrolledAsync(courseId, studentId, cancellationToken);
        if (!isEnrolled)
        {
            return Fail<ReviewResponse>("not_enrolled", "Only enrolled students can review this course.", ErrorType.Forbidden);
        }

        var progress = await _repository.GetStudentProgressAsync(courseId, studentId, cancellationToken);
        if (progress < 20m)
        {
            return Fail<ReviewResponse>("insufficient_progress", "You must complete at least 20% of the course before reviewing.", ErrorType.Forbidden);
        }

        var existing = await _repository.FindReviewByCourseAndStudentAsync(courseId, studentId, cancellationToken);
        if (existing is not null)
        {
            return Fail<ReviewResponse>("already_reviewed", "You have already reviewed this course. Use PUT to update.", ErrorType.Conflict);
        }

        var ratingResult = Rating.Create(request.Rating);
        if (!ratingResult.IsSuccess)
        {
            return Fail<ReviewResponse>(ratingResult.Error!.Code, ratingResult.Error.Description, ratingResult.Error.Type);
        }

        var reviewResult = Review.Create(courseId, studentId, ratingResult.Value, request.Comment, _clock);
        if (!reviewResult.IsSuccess)
        {
            return Fail<ReviewResponse>(reviewResult.Error!.Code, reviewResult.Error.Description, reviewResult.Error.Type);
        }

        var review = reviewResult.Value;
        await _repository.AddReviewAsync(review, cancellationToken);

        var course = await _repository.FindCourseByIdAsync(courseId, cancellationToken: cancellationToken);
        if (course is not null)
        {
            course.UpdateRating(ratingResult.Value, course.RatingCount, course.AverageRating);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = new ReviewResponse(
            review.Id,
            review.CourseId,
            new StudentSummaryResponse(studentId, "", null),
            review.Rating.Value,
            review.Comment,
            review.CreatedAt,
            review.UpdatedAt);

        return Result<ReviewResponse>.Success(response);
    }

    public async Task<Result<ReviewResponse>> UpdateReviewAsync(
        Guid reviewId,
        Guid studentId,
        UpdateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var review = await _repository.FindReviewAsync(reviewId, cancellationToken);
        if (review is null || review.StudentId != studentId)
        {
            return Fail<ReviewResponse>("review_not_found", "Review not found or access denied.", ErrorType.NotFound);
        }

        var oldRating = review.Rating;
        var ratingResult = Rating.Create(request.Rating);
        if (!ratingResult.IsSuccess)
        {
            return Fail<ReviewResponse>(ratingResult.Error!.Code, ratingResult.Error.Description, ratingResult.Error.Type);
        }

        var result = review.Update(ratingResult.Value, request.Comment);
        if (!result.IsSuccess)
        {
            return Fail<ReviewResponse>(result.Error!.Code, result.Error.Description, result.Error.Type);
        }

        var course = await _repository.FindCourseByIdAsync(review.CourseId, cancellationToken: cancellationToken);
        if (course is not null)
        {
            course.UpdateRatingOnEdit(oldRating, ratingResult.Value);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var response = new ReviewResponse(
            review.Id,
            review.CourseId,
            new StudentSummaryResponse(studentId, "", null),
            review.Rating.Value,
            review.Comment,
            review.CreatedAt,
            review.UpdatedAt);

        return Result<ReviewResponse>.Success(response);
    }

    public async Task<Result> DeleteReviewAsync(
        Guid reviewId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var review = await _repository.FindReviewAsync(reviewId, cancellationToken);
        if (review is null || review.StudentId != studentId)
        {
            return Fail("review_not_found", "Review not found or access denied.", ErrorType.NotFound);
        }

        var deletedRating = review.Rating;

        var course = await _repository.FindCourseByIdAsync(review.CourseId, cancellationToken: cancellationToken);
        if (course is not null)
        {
            course.UpdateRatingOnDelete(deletedRating);
        }

        await _repository.RemoveReviewAsync(review, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // ==================== Admin Force Unpublish ====================

    public async Task<Result> ForceUnpublishCourseAsync(
        Guid courseId,
        Guid adminId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.FindCourseByIdAsync(courseId, cancellationToken: cancellationToken);
        if (course is null)
        {
            return Fail("course_not_found", "Course not found.", ErrorType.NotFound);
        }

        var result = course.Unpublish(_clock, isAdmin: true);
        if (!result.IsSuccess)
        {
            return result;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // ==================== Helpers ====================

    private CourseDetailsResponse MapCourseDetails(Course course, bool? isEnrolled = null, decimal? progressPercent = null)
    {
        return new CourseDetailsResponse(
            course.Id,
            course.Slug.Value,
            course.Title,
            course.Subtitle,
            course.Description,
            course.ThumbnailUrl,
            new InstructorSummaryResponse(course.InstructorId, "", null),
            course.Price.ToMajorUnits(),
            course.Price.Currency,
            course.AverageRating,
            course.RatingCount,
            course.StudentCount,
            course.Level,
            course.Language,
            new CategorySummaryResponse(course.CategoryId, course.Category?.Name ?? "", ""),
            course.LearningOutcomes,
            course.Requirements,
            course.Tags,
            course.TotalDurationSeconds,
            course.Sections.Where(s => !s.IsDeleted)
                .OrderBy(s => s.SortOrder)
                .Select(MapSection)
                .ToList(),
            course.Status.ToString(),
            course.PublishedAt,
            course.CreatedAt,
            course.UpdatedAt,
            isEnrolled,
            progressPercent);
    }

    private SectionResponse MapSection(Section section)
    {
        return new SectionResponse(
            section.Id,
            section.Title,
            section.SortOrder,
            section.Lessons.Where(l => !l.IsDeleted)
                .OrderBy(l => l.SortOrder)
                .Select(MapLesson)
                .ToList());
    }

    private LessonResponse MapLesson(Lesson lesson)
    {
        return new LessonResponse(
            lesson.Id,
            lesson.Title,
            lesson.Type.ToString(),
            lesson.DurationSeconds,
            lesson.IsPreview,
            lesson.Type == LessonType.Video ? lesson.VideoState.ToString() : null);
    }

    private CategoryResponse MapCategoryTree(Category category)
    {
        return new CategoryResponse(
            category.Id,
            category.Name,
            category.Name.ToLower().Replace(" ", "-"),
            category.Description,
            category.ParentId,
            category.SortOrder,
            category.CourseCount,
            category.Children.OrderBy(c => c.SortOrder).Select(MapCategoryTree).ToList());
    }

    private CategoryResponse MapCategory(Category category)
    {
        return new CategoryResponse(
            category.Id,
            category.Name,
            category.Name.ToLower().Replace(" ", "-"),
            category.Description,
            category.ParentId,
            category.SortOrder,
            category.CourseCount,
            Array.Empty<CategoryResponse>());
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) => Result<T>.Failure(new Error(code, description, type));
    private static Result Fail(string code, string description, ErrorType type = ErrorType.Failure) => Result.Failure(new Error(code, description, type));
}