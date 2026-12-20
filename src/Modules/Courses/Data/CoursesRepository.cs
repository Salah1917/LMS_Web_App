using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Domain;
using Lms.SharedKernel.Common;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Courses.Data;

/// <summary>
/// EF Core implementation of <see cref="ICoursesRepository"/>.
/// </summary>
public sealed class CoursesRepository : ICoursesRepository
{
    private readonly CoursesDbContext _db;

    public CoursesRepository(CoursesDbContext db)
    {
        _db = db;
    }

    public async Task<Course?> FindCourseByIdAsync(Guid courseId, bool includeSections = false, bool includeCategory = false, CancellationToken cancellationToken = default)
    {
        var query = _db.Courses.AsQueryable();

        if (includeSections)
        {
            query = query.Include(c => c.Sections.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Lessons.Where(l => !l.IsDeleted));
        }

        if (includeCategory)
        {
            query = query.Include(c => c.Category);
        }

        return await query.FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
    }

    public async Task<Course?> FindCourseBySlugAsync(string slug, bool includeSections = false, bool includeCategory = false, CancellationToken cancellationToken = default)
    {
        var query = _db.Courses.AsQueryable();

        if (includeSections)
        {
            query = query.Include(c => c.Sections.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Lessons.Where(l => !l.IsDeleted));
        }

        if (includeCategory)
        {
            query = query.Include(c => c.Category);
        }

        return await query.FirstOrDefaultAsync(c => c.Slug.Value == slug, cancellationToken);
    }

    public async Task<Course?> FindCourseByIdForInstructorAsync(Guid courseId, Guid instructorId, bool includeSections = false, CancellationToken cancellationToken = default)
    {
        var query = _db.Courses.Where(c => c.Id == courseId && c.InstructorId == instructorId);

        if (includeSections)
        {
            query = query.Include(c => c.Sections.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Lessons.Where(l => !l.IsDeleted));
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public Task AddCourseAsync(Course course, CancellationToken cancellationToken = default)
    {
        _db.Courses.Add(course);
        return Task.CompletedTask;
    }

    public async Task<Result<PagedResult<CourseSummaryResponse>>> SearchCoursesAsync(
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
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var q = _db.Courses
            .Where(c => c.Status == CourseStatus.Published)
            .Include(c => c.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var searchTerm = query.Trim();
            q = q.Where(c =>
                c.Title.Contains(searchTerm) ||
                c.Subtitle!.Contains(searchTerm) ||
                c.Description.Contains(searchTerm) ||
                c.Tags.Contains(searchTerm));
        }

        if (categoryId.HasValue)
        {
            q = q.Where(c => c.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(level))
        {
            q = q.Where(c => c.Level == level);
        }

        if (minPrice.HasValue)
        {
            q = q.Where(c => c.Price.Amount >= (long)(minPrice.Value * 100));
        }

        if (maxPrice.HasValue)
        {
            q = q.Where(c => c.Price.Amount <= (long)(maxPrice.Value * 100));
        }

        if (!string.IsNullOrWhiteSpace(language))
        {
            q = q.Where(c => c.Language == language);
        }

        if (minRating.HasValue)
        {
            q = q.Where(c => c.AverageRating >= minRating.Value);
        }

        // Sorting
        q = sort?.ToLowerInvariant() switch
        {
            "popular" => q.OrderByDescending(c => c.StudentCount),
            "newest" => q.OrderByDescending(c => c.CreatedAt),
            "rating" => q.OrderByDescending(c => c.AverageRating).ThenByDescending(c => c.RatingCount),
            "price_asc" => q.OrderBy(c => c.Price.Amount),
            _ => q.OrderByDescending(c => c.CreatedAt)
        };

        var totalCount = await q.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CourseSummaryResponse(
                c.Id,
                c.Slug.Value,
                c.Title,
                c.Subtitle,
                c.ThumbnailUrl,
                new InstructorSummaryResponse(c.InstructorId, "", null), // Instructor details would come from Users module
                c.Price.ToMajorUnits(),
                c.Price.Currency,
                c.AverageRating,
                c.RatingCount,
                c.StudentCount,
                c.Level,
                c.Language,
                new CategorySummaryResponse(c.CategoryId, c.Category!.Name, ""))) // Category slug would need to be fetched
            .ToListAsync(cancellationToken);

        // Note: In a real implementation, we'd fetch instructor and category details
        // For now, we return the basic data

        return Result<PagedResult<CourseSummaryResponse>>.Success(new PagedResult<CourseSummaryResponse>(
            items,
            page,
            pageSize,
            totalCount,
            totalPages));
    }

    public async Task<IReadOnlyList<InstructorCourseResponse>> GetInstructorCoursesAsync(Guid instructorId, CancellationToken cancellationToken = default)
    {
        return await _db.Courses
            .Where(c => c.InstructorId == instructorId)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new InstructorCourseResponse(
                c.Id,
                c.Slug.Value,
                c.Title,
                c.Status.ToString(),
                c.Price.ToMajorUnits(),
                c.Price.Currency,
                c.StudentCount,
                c.AverageRating,
                c.TotalDurationSeconds,
                c.PublishedAt,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<Section?> FindSectionAsync(Guid sectionId, CancellationToken cancellationToken = default)
    {
        return await _db.Sections
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken);
    }

    public async Task<Section?> FindSectionWithCourseAsync(Guid sectionId, CancellationToken cancellationToken = default)
    {
        return await _db.Sections
            .IgnoreQueryFilters()
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken);
    }

    public async Task<Lesson?> FindLessonAsync(Guid lessonId, CancellationToken cancellationToken = default)
    {
        return await _db.Lessons
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
    }

    public async Task<Lesson?> FindLessonWithCourseAsync(Guid lessonId, CancellationToken cancellationToken = default)
    {
        return await _db.Lessons
            .IgnoreQueryFilters()
            .Include(l => l.Section)
            .ThenInclude(s => s!.Course!)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
    }

    public async Task<Category?> FindCategoryByIdAsync(Guid categoryId, bool includeChildren = false, CancellationToken cancellationToken = default)
    {
        var query = _db.Categories.AsQueryable();

        if (includeChildren)
        {
            query = query.Include(c => c.Children);
        }

        return await query.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);
    }

    public async Task<Category?> FindCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        // Category doesn't have a slug property yet - would need to be added
        return await _db.Categories.FirstOrDefaultAsync(c => c.Name.ToLower() == slug.ToLower(), cancellationToken);
    }

    public async Task<IReadOnlyList<Category>> GetRootCategoriesAsync(bool includeChildren = true, CancellationToken cancellationToken = default)
    {
        var query = _db.Categories.Where(c => c.ParentId == null);

        if (includeChildren)
        {
            query = query.Include(c => c.Children.OrderBy(ch => ch.SortOrder));
        }

        return await query.OrderBy(c => c.SortOrder).ToListAsync(cancellationToken);
    }

    public Task AddCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        _db.Categories.Add(category);
        return Task.CompletedTask;
    }

    public async Task<bool> CategoryHasCoursesAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        return await _db.Courses.AnyAsync(c => c.CategoryId == categoryId, cancellationToken);
    }

    public async Task<bool> SlugExistsAsync(string slug, Guid? excludeCourseId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Courses.Where(c => c.Slug.Value == slug);
        if (excludeCourseId.HasValue)
        {
            query = query.Where(c => c.Id != excludeCourseId.Value);
        }
        return await query.AnyAsync(cancellationToken);
    }

    public Task RemoveCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        _db.Categories.Remove(category);
        return Task.CompletedTask;
    }

    public async Task<Review?> FindReviewAsync(Guid reviewId, CancellationToken cancellationToken = default)
    {
        return await _db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
    }

    public async Task<Review?> FindReviewByCourseAndStudentAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
    {
        return await _db.Reviews.FirstOrDefaultAsync(r => r.CourseId == courseId && r.StudentId == studentId, cancellationToken);
    }

    public async Task<Result<PagedResult<ReviewResponse>>> GetCourseReviewsAsync(
        Guid courseId,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var q = _db.Reviews.Where(r => r.CourseId == courseId);

        q = sort?.ToLowerInvariant() switch
        {
            "recent" => q.OrderByDescending(r => r.CreatedAt),
            "highest" => q.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            "lowest" => q.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            _ => q.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await q.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReviewResponse(
                r.Id,
                r.CourseId,
                new StudentSummaryResponse(r.StudentId, "", null), // Student details from Users module
                r.Rating.Value,
                r.Comment,
                r.CreatedAt,
                r.UpdatedAt))
            .ToListAsync(cancellationToken);

        var distribution = await GetRatingDistributionAsync(courseId, cancellationToken);

        return Result<PagedResult<ReviewResponse>>.Success(new PagedResult<ReviewResponse>(
            items,
            page,
            pageSize,
            totalCount,
            totalPages));
    }

    public async Task<RatingDistributionResponse> GetRatingDistributionAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        var reviews = await _db.Reviews
            .Where(r => r.CourseId == courseId)
            .Select(r => r.Rating.Value)
            .ToListAsync(cancellationToken);

        return new RatingDistributionResponse(
            reviews.Count(r => r == 1),
            reviews.Count(r => r == 2),
            reviews.Count(r => r == 3),
            reviews.Count(r => r == 4),
            reviews.Count(r => r == 5));
    }

    public Task AddReviewAsync(Review review, CancellationToken cancellationToken = default)
    {
        _db.Reviews.Add(review);
        return Task.CompletedTask;
    }

    public Task RemoveReviewAsync(Review review, CancellationToken cancellationToken = default)
    {
        _db.Reviews.Remove(review);
        return Task.CompletedTask;
    }

    public Task<bool> IsStudentEnrolledAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
    {
        // This would call the Enrollment module's public API
        // For now, return false - will be implemented when Enrollment module exists
        return Task.FromResult(false);
    }

    public Task<decimal> GetStudentProgressAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
    {
        // This would call the Progress module's public API
        return Task.FromResult(0m);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}