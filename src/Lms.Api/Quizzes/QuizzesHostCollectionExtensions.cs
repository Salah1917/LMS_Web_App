using Lms.Modules.Certificates.Services;
using Lms.Modules.Courses.Data;
using Lms.Modules.Enrollment;
using Lms.Modules.Progress;
using Lms.Modules.Quizzes.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Api.Quizzes;

/// <summary>
/// Host adapter for quiz lesson access. Quizzes never references Enrollment or
/// Courses; the composition root supplies both checks through the public seams.
/// </summary>
internal sealed class QuizLessonAccessAdapter(IEnrollmentApi enrollment, CoursesDbContext courses) : IQuizLessonAccess
{
    public Task<bool> CanAccessCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default) =>
        enrollment.CanAccess(userId, courseId, cancellationToken);

    public async Task<bool> IsInstructorOwnerAsync(Guid instructorId, Guid courseId, CancellationToken cancellationToken = default) =>
        await courses.Courses.AsNoTracking()
            .AnyAsync(c => c.Id == courseId && c.InstructorId == instructorId, cancellationToken);
}

/// <summary>
/// Passing a quiz lesson marks the lesson complete through Progress's public API.
/// </summary>
internal sealed class QuizLessonCompletionAdapter(IProgressApi progress) : IQuizLessonCompletion
{
    public async Task CompleteLessonAsync(Guid userId, Guid lessonId, CancellationToken cancellationToken = default) =>
        await progress.CompleteLessonAsync(userId, lessonId, completed: true, cancellationToken);
}

/// <summary>
/// Certificate issuance gate backed by Quizzes. Courses without quizzes pass.
/// </summary>
internal sealed class CertificateRequiredQuizzesAdapter(Lms.Modules.Quizzes.IQuizzesApi quizzes) : ICertificateRequiredQuizzes
{
    public async Task<Lms.SharedKernel.Common.Result> EnsureRequiredQuizzesPassedAsync(
        Guid userId,
        Guid courseId,
        DateTimeOffset completedAt,
        CancellationToken cancellationToken = default) =>
        await quizzes.EnsureRequiredQuizzesPassedAsync(userId, courseId, cancellationToken);
}

public static class QuizzesHostCollectionExtensions
{
    public static IServiceCollection AddQuizzesIntegration(this IServiceCollection services)
    {
        services.RemoveAll<IQuizLessonAccess>();
        services.AddScoped<IQuizLessonAccess, QuizLessonAccessAdapter>();

        services.RemoveAll<IQuizLessonCompletion>();
        services.AddScoped<IQuizLessonCompletion, QuizLessonCompletionAdapter>();

        services.RemoveAll<ICertificateRequiredQuizzes>();
        services.AddScoped<ICertificateRequiredQuizzes, CertificateRequiredQuizzesAdapter>();

        return services;
    }
}
