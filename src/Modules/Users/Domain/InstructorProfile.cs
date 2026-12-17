using Lms.SharedKernel.Domain;

namespace Lms.Modules.Users.Domain;

/// <summary>
/// Instructor-specific aggregates. Until Courses/Progress/Analytics write real
/// counts, these summaries default to zero and the public course list is empty.
/// </summary>
public sealed class InstructorProfile : Entity<Guid>
{
    private InstructorProfile()
    {
    }

    private InstructorProfile(Guid userId, DateTimeOffset now)
        : base(userId)
    {
        UpdatedAt = now;
    }

    /// <summary>
    /// The instructor profile is keyed by the user id; one profile per instructor.
    /// </summary>
    public Guid UserId => Id;

    public int CourseCount { get; private set; }

    public int StudentCount { get; private set; }

    public decimal AverageRating { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static InstructorProfile Create(Guid userId, DateTimeOffset now) => new(userId, now);
}