using Lms.Modules.Quizzes.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Quizzes;

public interface IQuizzesApi
{
    Task<Result<QuizResponse>> CreateQuizAsync(Guid instructorId, CreateQuizRequest request, CancellationToken cancellationToken = default);
    Task<Result<QuizResponse>> GetQuizForInstructorAsync(Guid instructorId, Guid quizId, CancellationToken cancellationToken = default);
    Task<Result<QuizResponse>> UpdateQuizAsync(Guid instructorId, Guid quizId, UpdateQuizRequest request, CancellationToken cancellationToken = default);
    Task<Result<QuizQuestionDto>> AddQuestionAsync(Guid instructorId, Guid quizId, CreateQuestionRequest request, CancellationToken cancellationToken = default);
    Task<Result<QuizQuestionDto>> UpdateQuestionAsync(Guid instructorId, Guid quizId, Guid questionId, UpdateQuestionRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteQuestionAsync(Guid instructorId, Guid quizId, Guid questionId, CancellationToken cancellationToken = default);
    Task<Result<QuizResultsResponse>> GetQuizResultsAsync(Guid instructorId, Guid quizId, CancellationToken cancellationToken = default);

    Task<Result<StartAttemptResponse>> StartAttemptAsync(Guid studentId, Guid quizId, CancellationToken cancellationToken = default);
    Task<Result<AttemptResultResponse>> SubmitAttemptAsync(Guid studentId, Guid attemptId, SubmitAttemptRequest request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<AttemptSummaryResponse>>> GetMyAttemptsAsync(Guid studentId, Guid quizId, CancellationToken cancellationToken = default);

    /// <summary>Certificate gate: succeeds when every quiz in the course has a passing attempt for the student.</summary>
    Task<Result> EnsureRequiredQuizzesPassedAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default);
}
