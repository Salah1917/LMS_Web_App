using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Published when a course is unpublished (by instructor or admin).
/// </summary>
public sealed class CourseUnpublished : DomainEvent, INotification
{
    public Guid CourseId { get; }
    public Guid InstructorId { get; }

    public CourseUnpublished(
        Guid courseId,
        Guid instructorId,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        CourseId = courseId;
        InstructorId = instructorId;
    }
}