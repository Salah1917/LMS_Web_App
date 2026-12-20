using Lms.SharedKernel.Common;

namespace Lms.Modules.Certificates.Services;

/// <summary>No required quizzes today; Quizzes can provide a replacement.</summary>
public sealed class NoOpCertificateRequiredQuizzes : ICertificateRequiredQuizzes
{
    public Task<Result> EnsureRequiredQuizzesPassedAsync(
        Guid userId,
        Guid courseId,
        DateTimeOffset completedAt,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Result.Success());
    }
}