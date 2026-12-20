namespace Lms.Modules.Media.Services;

/// <summary>
/// Clean seam for course ownership and enrollment access checks. Courses and
/// Enrollment own those facts; until they are wired, the default implementation
/// is configurable and deliberately conservative for students.
/// </summary>
public interface ILessonAccessGuard
{
    Task<bool> IsLessonInstructorAsync(Guid lessonId, Guid instructorId, CancellationToken cancellationToken = default);
    Task<bool> CanStudentAccessAsync(Guid lessonId, Guid studentId, CancellationToken cancellationToken = default);
    Task<bool> IsPreviewLessonAsync(Guid lessonId, CancellationToken cancellationToken = default);
}
