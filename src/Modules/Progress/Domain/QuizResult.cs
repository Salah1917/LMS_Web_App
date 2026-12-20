using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Progress.Domain;

/// <summary>
/// Latest quiz result for a user/course/quiz. Upserted from the SharedKernel
/// <c>QuizSubmitted</c> event so Progress never references the Quizzes module.
/// </summary>
public sealed class QuizResult : Entity<Guid>
{
    // EF Core constructor
    private QuizResult() : base(Guid.Empty)
    {
    }

    private QuizResult(
        Guid id,
        Guid userId,
        Guid courseId,
        Guid? lessonId,
        Guid quizId,
        int score,
        int maxScore,
        DateTimeOffset now)
        : base(id)
    {
        UserId = userId;
        CourseId = courseId;
        LessonId = lessonId;
        QuizId = quizId;
        Score = score;
        MaxScore = maxScore;
        CompletedAt = now;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? LessonId { get; private set; }
    public Guid QuizId { get; private set; }
    public int Score { get; private set; }
    public int MaxScore { get; private set; }
    public DateTimeOffset CompletedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<QuizResult> Create(
        Guid userId,
        Guid courseId,
        Guid quizId,
        int score,
        int maxScore,
        Guid? lessonId,
        IClock? clock = null)
    {
        if (userId == Guid.Empty)
        {
            return Fail<QuizResult>("user_id_required", "A user id is required.");
        }
        if (courseId == Guid.Empty)
        {
            return Fail<QuizResult>("course_id_required", "A course id is required.");
        }
        if (quizId == Guid.Empty)
        {
            return Fail<QuizResult>("quiz_id_required", "A quiz id is required.");
        }
        if (maxScore <= 0)
        {
            return Fail<QuizResult>("max_score_invalid", "Maximum score must be greater than zero.");
        }
        if (score < 0 || score > maxScore)
        {
            return Fail<QuizResult>("score_invalid", "Score must be between zero and the maximum score.");
        }

        clock ??= new SystemClock();
        var now = clock.UtcNow;
        return Result<QuizResult>.Success(
            new QuizResult(Guid.NewGuid(), userId, courseId, lessonId, quizId, score, maxScore, now));
    }

    public Result RecordResult(int score, int maxScore, IClock? clock = null)
    {
        if (maxScore <= 0)
        {
            return Fail("max_score_invalid", "Maximum score must be greater than zero.");
        }
        if (score < 0 || score > maxScore)
        {
            return Fail("score_invalid", "Score must be between zero and the maximum score.");
        }

        clock ??= new SystemClock();
        var now = clock.UtcNow;
        Score = score;
        MaxScore = maxScore;
        CompletedAt = now;
        UpdatedAt = now;
        return Result<QuizResult>.Success();
    }

    private static Result<T> Fail<T>(string code, string description) =>
        Result<T>.Failure(new Error(code, description, ErrorType.Validation));

    private static Result Fail(string code, string description) =>
        Result.Failure(new Error(code, description, ErrorType.Validation));
}