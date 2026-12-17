using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Student review for a course.
/// </summary>
public sealed class Review : Entity<Guid>
{
    public const int MaxCommentLength = 5000;

    // EF Core constructor
    private Review() : base() { }

    private Review(
        Guid id,
        Guid courseId,
        Guid studentId,
        Rating rating,
        string? comment,
        IClock clock)
        : base(id)
    {
        CourseId = courseId;
        StudentId = studentId;
        Rating = rating;
        Comment = comment;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
    }

    public Guid CourseId { get; private set; }
    public Guid StudentId { get; private set; }
    public Rating Rating { get; private set; } = null!;
    public string? Comment { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Review> Create(
        Guid courseId,
        Guid studentId,
        Rating rating,
        string? comment,
        IClock clock)
    {
        if (comment?.Length > MaxCommentLength)
        {
            return Result<Review>.Failure("comment_too_long", $"Comment cannot exceed {MaxCommentLength} characters.");
        }

        return Result<Review>.Success(new Review(
            Guid.NewGuid(),
            courseId,
            studentId,
            rating,
            comment?.Trim(),
            clock));
    }

    public Result Update(Rating rating, string? comment)
    {
        if (comment?.Length > MaxCommentLength)
        {
            return Result.Failure("comment_too_long", $"Comment cannot exceed {MaxCommentLength} characters.");
        }

        Rating = rating;
        Comment = comment?.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }
}