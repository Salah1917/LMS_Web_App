using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Analytics.Domain;

/// <summary>
/// Read-model projection of daily course enrollments. Projected idempotently
/// from <see cref="Lms.SharedKernel.Events.CourseEnrolled"/> so the Analytics
/// module never queries the Enrollment module's tables.
/// </summary>
public sealed class DailyEnrollment : Entity<Guid>
{
    public const int MaxDateKeyLength = 16; // "yyyy-MM-dd"

    private DailyEnrollment() : base(Guid.Empty) { }

    private DailyEnrollment(
        Guid id,
        string dateKey,
        Guid courseId,
        int enrollmentCount,
        DateTimeOffset occurredAt)
        : base(id)
    {
        DateKey = dateKey;
        CourseId = courseId;
        EnrollmentCount = enrollmentCount;
        OccurredAt = occurredAt;
    }

    public string DateKey { get; private set; } = string.Empty;
    public Guid CourseId { get; private set; }
    public int EnrollmentCount { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    public static DailyEnrollment Create(
        string dateKey,
        Guid courseId,
        int enrollmentCount,
        DateTimeOffset occurredAt)
    {
        if (string.IsNullOrWhiteSpace(dateKey))
        {
            throw new ArgumentException("Date key is required.", nameof(dateKey));
        }

        if (dateKey.Length > MaxDateKeyLength)
        {
            throw new ArgumentException($"Date key cannot exceed {MaxDateKeyLength} characters.", nameof(dateKey));
        }

        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Course id is required.", nameof(courseId));
        }

        return new DailyEnrollment(
            Guid.NewGuid(),
            dateKey.Trim(),
            courseId,
            enrollmentCount,
            occurredAt);
    }

    public void AddEnrollments(int count, DateTimeOffset occurredAt)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Enrollment count cannot be negative.");
        }

        EnrollmentCount += count;
        OccurredAt = occurredAt;
    }
}

/// <summary>
/// Read-model aggregation of per-course metrics. Projected idempotently from
/// <see cref="Lms.SharedKernel.Events.CourseEnrolled"/>,
/// <see cref="Lms.SharedKernel.Events.LessonCompleted"/>,
/// <see cref="Lms.SharedKernel.Events.CourseCompleted"/>,
/// <see cref="Lms.SharedKernel.Events.PaymentSucceeded"/> and
/// <see cref="Lms.SharedKernel.Events.PaymentRefunded"/>.
/// </summary>
public sealed class CourseMetrics : Entity<Guid>
{
    public const int MaxCurrencyLength = 3;

    private CourseMetrics() : base(Guid.Empty) { }

    private CourseMetrics(
        Guid id,
        Guid courseId,
        Guid instructorId,
        int totalEnrollments,
        int totalCompletions,
        decimal totalRevenue,
        decimal totalRefunds,
        string currency,
        DateTimeOffset updatedAt)
        : base(id)
    {
        CourseId = courseId;
        InstructorId = instructorId;
        TotalEnrollments = totalEnrollments;
        TotalCompletions = totalCompletions;
        TotalRevenue = totalRevenue;
        TotalRefunds = totalRefunds;
        Currency = currency;
        UpdatedAt = updatedAt;
    }

    public Guid CourseId { get; private set; }
    public Guid InstructorId { get; private set; }
    public int TotalEnrollments { get; private set; }
    public int TotalCompletions { get; private set; }
    public decimal TotalRevenue { get; private set; }
    public decimal TotalRefunds { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }

    public decimal NetRevenue => TotalRevenue - TotalRefunds;
    public double CompletionRate => TotalEnrollments == 0 ? 0 : (double)TotalCompletions / TotalEnrollments * 100;

    public static CourseMetrics Create(
        Guid courseId,
        Guid instructorId,
        string currency,
        DateTimeOffset now)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Course id is required.", nameof(courseId));
        }

        if (instructorId == Guid.Empty)
        {
            throw new ArgumentException("Instructor id is required.", nameof(instructorId));
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Length > MaxCurrencyLength)
        {
            throw new ArgumentException($"Currency must be a non-empty code of at most {MaxCurrencyLength} characters.", nameof(currency));
        }

        return new CourseMetrics(
            Guid.NewGuid(),
            courseId,
            instructorId,
            0,
            0,
            0,
            0,
            currency.Trim().ToUpperInvariant(),
            now);
    }

    public void RecordEnrollment(DateTimeOffset occurredAt)
    {
        TotalEnrollments++;
        UpdatedAt = occurredAt;
    }

    public void RecordCompletion(DateTimeOffset occurredAt)
    {
        TotalCompletions++;
        UpdatedAt = occurredAt;
    }

    public void RecordRevenue(decimal amount, DateTimeOffset occurredAt)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Revenue amount cannot be negative.");
        }

        TotalRevenue += amount;
        UpdatedAt = occurredAt;
    }

    public void RecordRefund(decimal amount, DateTimeOffset occurredAt)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Refund amount cannot be negative.");
        }

        TotalRefunds += amount;
        UpdatedAt = occurredAt;
    }
}

/// <summary>
/// Read-model aggregation of per-lesson completion and drop-off. Projected
/// idempotently from <see cref="Lms.SharedKernel.Events.LessonCompleted"/>.
/// </summary>
public sealed class LessonMetrics : Entity<Guid>
{
    private LessonMetrics() : base(Guid.Empty) { }

    private LessonMetrics(
        Guid id,
        Guid courseId,
        Guid lessonId,
        int startedCount,
        int completedCount,
        DateTimeOffset updatedAt)
        : base(id)
    {
        CourseId = courseId;
        LessonId = lessonId;
        StartedCount = startedCount;
        CompletedCount = completedCount;
        UpdatedAt = updatedAt;
    }

    public Guid CourseId { get; private set; }
    public Guid LessonId { get; private set; }
    public int StartedCount { get; private set; }
    public int CompletedCount { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public double DropOffRate => StartedCount == 0 ? 0 : (double)(StartedCount - CompletedCount) / StartedCount * 100;

    public static LessonMetrics Create(
        Guid courseId,
        Guid lessonId,
        DateTimeOffset now)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Course id is required.", nameof(courseId));
        }

        if (lessonId == Guid.Empty)
        {
            throw new ArgumentException("Lesson id is required.", nameof(lessonId));
        }

        return new LessonMetrics(
            Guid.NewGuid(),
            courseId,
            lessonId,
            0,
            0,
            now);
    }

    public void RecordStart(DateTimeOffset occurredAt)
    {
        StartedCount++;
        UpdatedAt = occurredAt;
    }

    public void RecordCompletion(DateTimeOffset occurredAt)
    {
        CompletedCount++;
        UpdatedAt = occurredAt;
    }
}

/// <summary>
/// Read-model aggregation of rating distribution for a course. Projected
/// idempotently from review events (stored as rating buckets).
/// </summary>
public sealed class RatingDistribution : Entity<Guid>
{
    public const int MinRating = 1;
    public const int MaxRating = 5;

    private RatingDistribution() : base(Guid.Empty) { }

    private RatingDistribution(
        Guid id,
        Guid courseId,
        int rating,
        int count,
        DateTimeOffset updatedAt)
        : base(id)
    {
        CourseId = courseId;
        Rating = rating;
        Count = count;
        UpdatedAt = updatedAt;
    }

    public Guid CourseId { get; private set; }
    public int Rating { get; private set; }
    public int Count { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static RatingDistribution Create(
        Guid courseId,
        int rating,
        DateTimeOffset now)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Course id is required.", nameof(courseId));
        }

        if (rating < MinRating || rating > MaxRating)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), $"Rating must be between {MinRating} and {MaxRating}.");
        }

        return new RatingDistribution(
            Guid.NewGuid(),
            courseId,
            rating,
            0,
            now);
    }

    public void Increment(DateTimeOffset occurredAt)
    {
        Count++;
        UpdatedAt = occurredAt;
    }
}

/// <summary>
/// Read-model tracking which students are enrolled in which courses.
/// Projected idempotently from <see cref="Lms.SharedKernel.Events.CourseEnrolled"/>.
/// </summary>
public sealed class StudentEnrollment : Entity<Guid>
{
    private StudentEnrollment() : base(Guid.Empty) { }

    private StudentEnrollment(
        Guid id,
        Guid userId,
        Guid courseId,
        DateTimeOffset enrolledAt)
        : base(id)
    {
        UserId = userId;
        CourseId = courseId;
        EnrolledAt = enrolledAt;
    }

    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public DateTimeOffset EnrolledAt { get; private set; }

    public static StudentEnrollment Create(
        Guid userId,
        Guid courseId,
        DateTimeOffset enrolledAt)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Course id is required.", nameof(courseId));
        }

        return new StudentEnrollment(
            Guid.NewGuid(),
            userId,
            courseId,
            enrolledAt);
    }
}
