namespace Lms.Modules.Quizzes.Services;

public interface IQuizLessonAccess
{
    Task<bool> CanAccessCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
    Task<bool> IsInstructorOwnerAsync(Guid instructorId, Guid courseId, CancellationToken cancellationToken = default);
}

public sealed class DenyAllQuizLessonAccess : IQuizLessonAccess
{
    public Task<bool> CanAccessCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task<bool> IsInstructorOwnerAsync(Guid instructorId, Guid courseId, CancellationToken cancellationToken = default) => Task.FromResult(false);
}

public interface IQuizLessonCompletion
{
    Task CompleteLessonAsync(Guid userId, Guid lessonId, CancellationToken cancellationToken = default);
}

public sealed class NoOpQuizLessonCompletion : IQuizLessonCompletion
{
    public Task CompleteLessonAsync(Guid userId, Guid lessonId, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
