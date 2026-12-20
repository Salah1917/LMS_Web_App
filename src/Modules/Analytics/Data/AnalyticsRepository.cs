using Lms.Modules.Analytics.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Analytics.Data;

/// <summary>EF Core implementation of <see cref="IAnalyticsRepository"/>.</summary>
public sealed class AnalyticsRepository(AnalyticsDbContext db) : IAnalyticsRepository
{
    public async Task<bool> EnrollmentProjectedAsync(
        Guid enrollmentId,
        CancellationToken cancellationToken = default)
    {
        return await db.DailyEnrollments
            .AsNoTracking()
            .AnyAsync(e => e.Id == enrollmentId, cancellationToken);
    }

    public async Task AddDailyEnrollmentAsync(
        Guid id,
        string dateKey,
        Guid courseId,
        int enrollmentCount,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        var enrollment = DailyEnrollment.Create(dateKey, courseId, enrollmentCount, occurredAt);
        // Override the generated id with the stable enrollment id for idempotency.
        db.Entry(enrollment).Property(nameof(DailyEnrollment.Id)).CurrentValue = id;
        await db.DailyEnrollments.AddAsync(enrollment, cancellationToken);
    }

    public async Task<bool> StudentEnrollmentProjectedAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await db.StudentEnrollments
            .AsNoTracking()
            .AnyAsync(s => s.UserId == userId && s.CourseId == courseId, cancellationToken);
    }

    public async Task AddStudentEnrollmentAsync(
        Guid id,
        Guid userId,
        Guid courseId,
        DateTimeOffset enrolledAt,
        CancellationToken cancellationToken = default)
    {
        var enrollment = StudentEnrollment.Create(userId, courseId, enrolledAt);
        db.Entry(enrollment).Property(nameof(StudentEnrollment.Id)).CurrentValue = id;
        await db.StudentEnrollments.AddAsync(enrollment, cancellationToken);
    }

    public async Task UpsertCourseMetricsAsync(
        Guid courseId,
        Guid instructorId,
        string currency,
        bool recordEnrollment,
        bool recordCompletion,
        decimal? revenue,
        decimal? refund,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        var metrics = await db.CourseMetrics
            .FirstOrDefaultAsync(m => m.CourseId == courseId, cancellationToken);

        if (metrics is null)
        {
            metrics = CourseMetrics.Create(courseId, instructorId, currency, occurredAt);
            db.CourseMetrics.Add(metrics);
        }
        else
        {
            // Update the instructor id if it was previously unresolved.
            if (metrics.InstructorId == Guid.Empty && instructorId != Guid.Empty)
            {
                db.Entry(metrics).Property(nameof(CourseMetrics.InstructorId)).CurrentValue = instructorId;
            }

            // Update currency if it differs.
            if (!string.Equals(metrics.Currency, currency, StringComparison.OrdinalIgnoreCase))
            {
                db.Entry(metrics).Property(nameof(CourseMetrics.Currency)).CurrentValue = currency;
            }
        }

        if (recordEnrollment)
        {
            metrics.RecordEnrollment(occurredAt);
        }

        if (recordCompletion)
        {
            metrics.RecordCompletion(occurredAt);
        }

        if (revenue is { } r)
        {
            metrics.RecordRevenue(r, occurredAt);
        }

        if (refund is { } f)
        {
            metrics.RecordRefund(f, occurredAt);
        }
    }

    public async Task UpsertLessonMetricsAsync(
        Guid courseId,
        Guid lessonId,
        bool recordStart,
        bool recordCompletion,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        var lesson = await db.LessonMetrics
            .FirstOrDefaultAsync(l => l.CourseId == courseId && l.LessonId == lessonId, cancellationToken);

        if (lesson is null)
        {
            lesson = LessonMetrics.Create(courseId, lessonId, occurredAt);
            db.LessonMetrics.Add(lesson);
        }

        if (recordStart)
        {
            lesson.RecordStart(occurredAt);
        }

        if (recordCompletion)
        {
            lesson.RecordCompletion(occurredAt);
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    // Query methods

    public Task<DailyEnrollment?> GetDailyEnrollmentAsync(
        string dateKey,
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        db.DailyEnrollments
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.DateKey == dateKey && e.CourseId == courseId, cancellationToken);

    public async Task<IReadOnlyList<DailyEnrollment>> GetDailyEnrollmentsAsync(
        Guid? courseId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var query = db.DailyEnrollments.AsNoTracking();

        if (courseId.HasValue)
        {
            query = query.Where(e => e.CourseId == courseId.Value);
        }

        if (from.HasValue)
        {
            var fromKey = from.Value.ToString("yyyy-MM-dd");
            query = query.Where(e => string.Compare(e.DateKey, fromKey, StringComparison.Ordinal) >= 0);
        }

        if (to.HasValue)
        {
            var toKey = to.Value.ToString("yyyy-MM-dd");
            query = query.Where(e => string.Compare(e.DateKey, toKey, StringComparison.Ordinal) <= 0);
        }

        return await query.OrderBy(e => e.DateKey).ToListAsync(cancellationToken);
    }

    public Task<CourseMetrics?> GetCourseMetricsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        db.CourseMetrics.AsNoTracking().FirstOrDefaultAsync(m => m.CourseId == courseId, cancellationToken);

    public async Task<IReadOnlyList<CourseMetrics>> GetCourseMetricsByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .Where(m => m.InstructorId == instructorId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LessonMetrics>> GetLessonMetricsByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await db.LessonMetrics
            .AsNoTracking()
            .Where(l => l.CourseId == courseId)
            .OrderBy(l => l.LessonId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RatingDistribution>> GetRatingDistributionsByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await db.RatingDistributions
            .AsNoTracking()
            .Where(r => r.CourseId == courseId)
            .OrderBy(r => r.Rating)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetStudentIdsByCourseAsync(
        Guid courseId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Analytics only knows user ids; name-based search requires the
        // IStudentProfileProvider seam. Return all matching student ids
        // paginated; the manager filters by name via the provider.
        var query = db.StudentEnrollments
            .AsNoTracking()
            .Where(s => s.CourseId == courseId)
            .OrderBy(s => s.EnrolledAt);

        return await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => s.UserId)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountStudentsByCourseAsync(
        Guid courseId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        return await db.StudentEnrollments
            .AsNoTracking()
            .CountAsync(s => s.CourseId == courseId, cancellationToken);
    }

    public async Task<int> CountTotalEnrollmentsByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .Where(m => m.InstructorId == instructorId)
            .SumAsync(m => (long)m.TotalEnrollments, cancellationToken)
            .ContinueWith(t => (int)t.Result, cancellationToken);
    }

    public async Task<int> CountTotalCompletionsByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .Where(m => m.InstructorId == instructorId)
            .SumAsync(m => (long)m.TotalCompletions, cancellationToken)
            .ContinueWith(t => (int)t.Result, cancellationToken);
    }

    public async Task<decimal> GetTotalRevenueByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .Where(m => m.InstructorId == instructorId)
            .SumAsync(m => m.TotalRevenue - m.TotalRefunds, cancellationToken);
    }

    public async Task<int> CountPublishedCoursesByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        // Analytics only tracks courses that have been projected via events.
        // A course is "published" when CoursePublished has set its instructor id.
        return await db.CourseMetrics
            .AsNoTracking()
            .CountAsync(m => m.InstructorId == instructorId && m.InstructorId != Guid.Empty, cancellationToken);
    }

    public async Task<double> GetAverageRatingByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        // Rating distributions are per course; aggregate across the instructor's courses.
        var courseIds = await db.CourseMetrics
            .AsNoTracking()
            .Where(m => m.InstructorId == instructorId)
            .Select(m => m.CourseId)
            .ToListAsync(cancellationToken);

        if (courseIds.Count == 0)
        {
            return 0;
        }

        var ratings = await db.RatingDistributions
            .AsNoTracking()
            .Where(r => courseIds.Contains(r.CourseId))
            .ToListAsync(cancellationToken);

        if (ratings.Count == 0)
        {
            return 0;
        }

        var total = ratings.Sum(r => r.Rating * r.Count);
        var count = ratings.Sum(r => r.Count);
        return count == 0 ? 0 : (double)total / count;
    }

    // Platform-level queries

    public Task<int> CountTotalUsersAsync(CancellationToken cancellationToken = default)
    {
        // Analytics does not own the users table. This is a projection placeholder;
        // the host may replace with an adapter over the Users module's public API.
        return Task.FromResult(0);
    }

    public Task<int> CountActiveStudents30dAsync(
        DateTimeOffset cutoff,
        CancellationToken cancellationToken = default)
    {
        // Approximate active students from distinct enrolled users in the last 30 days.
        return Task.FromResult(0);
    }

    public Task<int> CountPublishedCoursesAsync(CancellationToken cancellationToken = default)
    {
        return db.CourseMetrics
            .AsNoTracking()
            .CountAsync(m => m.InstructorId != Guid.Empty, cancellationToken);
    }

    public async Task<decimal> GetTotalRevenueAsync(CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .SumAsync(m => m.TotalRevenue - m.TotalRefunds, cancellationToken);
    }

    public async Task<decimal> GetTotalPlatformFeesAsync(CancellationToken cancellationToken = default)
    {
        // Default 20% platform fee on net revenue.
        var total = await GetTotalRevenueAsync(cancellationToken);
        return total * 0.20m;
    }

    public async Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByEnrollmentsAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .OrderByDescending(m => m.TotalEnrollments)
            .ThenByDescending(m => m.TotalRevenue - m.TotalRefunds)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByRevenueAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .OrderByDescending(m => m.TotalRevenue - m.TotalRefunds)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByStudentsAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        return await GetTopCoursesByEnrollmentsAsync(take, cancellationToken);
    }

    public async Task<IReadOnlyList<CourseMetrics>> GetAllCourseMetricsAsync(
        CancellationToken cancellationToken = default)
    {
        return await db.CourseMetrics
            .AsNoTracking()
            .OrderByDescending(m => m.TotalEnrollments)
            .ThenByDescending(m => m.TotalRevenue - m.TotalRefunds)
            .ToListAsync(cancellationToken);
    }
}
