using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Published when a course is published by its instructor.
/// </summary>
public sealed class CoursePublished : DomainEvent, INotification
{
    public Guid CourseId { get; }
    public Guid InstructorId { get; }
    public string Title { get; }
    public string Slug { get; }

    public CoursePublished(
        Guid courseId,
        Guid instructorId,
        string title,
        string slug,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        CourseId = courseId;
        InstructorId = instructorId;
        Title = title;
        Slug = slug;
    }
}