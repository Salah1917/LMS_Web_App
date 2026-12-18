using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Enrollment.Domain;

/// <summary>Published after a learner is enrolled in a course.</summary>
public sealed class CourseEnrolled : DomainEvent, INotification
{
    public Guid EnrollmentId { get; }
    public Guid UserId { get; }
    public Guid CourseId { get; }
    public string Source { get; }
    public bool IsInstructorSelfEnrollment { get; }
    public bool CountsForStatistics { get; }

    public CourseEnrolled(
        Guid enrollmentId,
        Guid userId,
        Guid courseId,
        EnrollmentSource source,
        bool isInstructorSelfEnrollment,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        EnrollmentId = enrollmentId;
        UserId = userId;
        CourseId = courseId;
        Source = source.ToString();
        IsInstructorSelfEnrollment = isInstructorSelfEnrollment;
        CountsForStatistics = !isInstructorSelfEnrollment;
    }
}
