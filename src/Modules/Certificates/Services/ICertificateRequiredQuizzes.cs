using Lms.SharedKernel.Common;

namespace Lms.Modules.Certificates.Services;

/// <summary>
/// Hook for module-specific issuance rules (for example required quizzes).
/// The default implementation allows issuance so Certificates works today and a
/// future Quizzes adapter can replace it without changing the handler.
/// </summary>
public interface ICertificateRequiredQuizzes
{
    Task<Result> EnsureRequiredQuizzesPassedAsync(
        Guid userId,
        Guid courseId,
        DateTimeOffset completedAt,
        CancellationToken cancellationToken = default);
}