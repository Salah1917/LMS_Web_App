using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Quizzes.Domain;

public sealed class QuizAttempt : AggregateRoot<Guid>
{
    private readonly List<AttemptAnswer> _answers = new();
    private QuizAttempt() : base(Guid.Empty) { }

    private QuizAttempt(Guid id, Guid quizId, Guid quizVersionId, Guid userId, Guid courseId, Guid? lessonId, int maxScore, int passPercent, DateTimeOffset startedAt, DateTimeOffset? expiresAt)
        : base(id)
    {
        QuizId = quizId;
        QuizVersionId = quizVersionId;
        UserId = userId;
        CourseId = courseId;
        LessonId = lessonId;
        MaxScore = maxScore;
        PassPercentSnapshot = passPercent;
        StartedAt = startedAt;
        ExpiresAt = expiresAt;
        Status = QuizAttemptStatus.InProgress;
    }

    public Guid QuizId { get; private set; }
    public Guid QuizVersionId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? LessonId { get; private set; }
    public int Score { get; private set; }
    public int MaxScore { get; private set; }
    public decimal ScorePercent { get; private set; }
    public bool Passed { get; private set; }
    public int PassPercentSnapshot { get; private set; }
    public QuizAttemptStatus Status { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public bool TimedOut { get; private set; }
    public string ShuffledQuestionOrderJson { get; private set; } = "[]";
    public string ShuffledOptionOrderJson { get; private set; } = "{}";
    public IReadOnlyCollection<AttemptAnswer> Answers => _answers.AsReadOnly();

    public static Result<QuizAttempt> Start(
        Quiz quiz,
        QuizVersion version,
        Guid userId,
        DateTimeOffset now,
        IReadOnlyList<Guid> shuffledQuestionIds,
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> shuffledOptionIdsByQuestion)
    {
        if (userId == Guid.Empty)
            return Result<QuizAttempt>.Failure(new Error("user_id_required", "A user id is required.", ErrorType.Validation));
        if (version.Questions.Count == 0)
            return Result<QuizAttempt>.Failure(new Error("quiz_has_no_questions", "The quiz has no questions.", ErrorType.Validation));

        var maxScore = version.Questions.Sum(q => q.Points);
        DateTimeOffset? expiresAt = version.TimeLimitMinutes is int minutes ? now.AddMinutes(minutes) : null;
        var attempt = new QuizAttempt(Guid.NewGuid(), quiz.Id, version.Id, userId, quiz.CourseId, quiz.LessonId, maxScore, version.PassPercent, now, expiresAt);
        attempt.SetShuffledOrder(shuffledQuestionIds, shuffledOptionIdsByQuestion);
        return Result<QuizAttempt>.Success(attempt);
    }

    public void SetShuffledOrder(IReadOnlyList<Guid> questionIds, IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> optionIdsByQuestion)
    {
        ShuffledQuestionOrderJson = System.Text.Json.JsonSerializer.Serialize(questionIds);
        ShuffledOptionOrderJson = System.Text.Json.JsonSerializer.Serialize(optionIdsByQuestion);
    }

    public IReadOnlyList<Guid> GetShuffledQuestionIds()
    {
        try { return System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(ShuffledQuestionOrderJson) ?? []; }
        catch { return []; }
    }

    public IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> GetShuffledOptionIdsByQuestion()
    {
        try
        {
            var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<Guid, List<Guid>>>(ShuffledOptionOrderJson);
            return dict?.ToDictionary(k => k.Key, v => (IReadOnlyList<Guid>)v.Value) ?? new Dictionary<Guid, IReadOnlyList<Guid>>();
        }
        catch { return new Dictionary<Guid, IReadOnlyList<Guid>>(); }
    }

    public Result Submit(
        QuizVersion version,
        IReadOnlyList<(Guid QuestionId, IReadOnlyList<Guid> SelectedOptionIds)> submittedAnswers,
        DateTimeOffset now,
        TimeSpan? gracePeriod = null)
    {
        if (Status == QuizAttemptStatus.Submitted)
            return Result.Failure(new Error("attempt_already_submitted", "This attempt has already been submitted.", ErrorType.Conflict));

        var effectiveGrace = gracePeriod ?? TimeSpan.FromSeconds(30);
        if (ExpiresAt.HasValue && now > ExpiresAt.Value.Add(effectiveGrace))
        {
            // still grade but flag timed out; requirement says timeout/grace flag
        }
        TimedOut = ExpiresAt.HasValue && now > ExpiresAt.Value.Add(effectiveGrace);

        var answersByQuestion = submittedAnswers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.Last().SelectedOptionIds.Distinct().ToList());

        decimal totalScore = 0m;
        _answers.Clear();
        foreach (var question in version.Questions.OrderBy(q => q.SortOrder).ThenBy(q => q.Id))
        {
            answersByQuestion.TryGetValue(question.Id, out var selected);
            selected ??= [];
            // Validate selected options belong to question
            var optionIds = question.Options.Select(o => o.Id).ToHashSet();
            selected = selected.Where(id => optionIds.Contains(id)).ToList();

            var correct = question.CorrectOptionIds().OrderBy(x => x).ToList();
            var selectedSorted = selected.OrderBy(x => x).ToList();
            bool isCorrect = selectedSorted.SequenceEqual(correct);
            decimal pointsAwarded;
            if (question.PartialCredit && correct.Count > 0)
            {
                // Proportional credit minus a symmetric penalty for incorrect selections.
                var correctSelected = selectedSorted.Count(id => correct.Contains(id));
                var incorrectSelected = selectedSorted.Count(id => !correct.Contains(id));
                var ratio = (decimal)correctSelected / correct.Count;
                var penalty = (decimal)incorrectSelected / correct.Count;
                pointsAwarded = Math.Max(0m, question.Points * (ratio - penalty));
            }
            else
            {
                // Default: all-or-nothing.
                pointsAwarded = isCorrect ? question.Points : 0m;
            }

            totalScore += pointsAwarded;
            _answers.Add(AttemptAnswer.Create(Id, question.Id, selectedSorted, correct, isCorrect, pointsAwarded, question.Points, now));
        }

        Score = (int)Math.Round(totalScore, MidpointRounding.AwayFromZero);
        if (Score < 0) Score = 0;
        if (Score > MaxScore) Score = MaxScore;
        ScorePercent = MaxScore == 0 ? 0m : Math.Round((decimal)Score / MaxScore * 100m, 2);
        Passed = ScorePercent >= PassPercentSnapshot;
        Status = QuizAttemptStatus.Submitted;
        SubmittedAt = now;
        return Result.Success();
    }
}

public enum QuizAttemptStatus
{
    InProgress,
    Submitted
}

public sealed class AttemptAnswer : Entity<Guid>
{
    private AttemptAnswer() : base(Guid.Empty) { }
    private AttemptAnswer(Guid id, Guid attemptId, Guid questionId, string selectedOptionIdsJson, string correctOptionIdsJson, bool isCorrect, decimal pointsAwarded, int pointsPossible, DateTimeOffset now)
        : base(id)
    {
        AttemptId = attemptId;
        QuestionId = questionId;
        SelectedOptionIdsJson = selectedOptionIdsJson;
        CorrectOptionIdsJson = correctOptionIdsJson;
        IsCorrect = isCorrect;
        PointsAwarded = pointsAwarded;
        PointsPossible = pointsPossible;
        CreatedAt = now;
    }

    public Guid AttemptId { get; private set; }
    public Guid QuestionId { get; private set; }
    public string SelectedOptionIdsJson { get; private set; } = "[]";
    public string CorrectOptionIdsJson { get; private set; } = "[]";
    public bool IsCorrect { get; private set; }
    public decimal PointsAwarded { get; private set; }
    public int PointsPossible { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    internal static AttemptAnswer Create(Guid attemptId, Guid questionId, IReadOnlyList<Guid> selected, IReadOnlyList<Guid> correct, bool isCorrect, decimal pointsAwarded, int pointsPossible, DateTimeOffset now)
        => new(Guid.NewGuid(), attemptId, questionId,
            System.Text.Json.JsonSerializer.Serialize(selected),
            System.Text.Json.JsonSerializer.Serialize(correct),
            isCorrect, pointsAwarded, pointsPossible, now);

    public IReadOnlyList<Guid> SelectedOptionIds() => DeserializeIds(SelectedOptionIdsJson);
    public IReadOnlyList<Guid> CorrectOptionIds() => DeserializeIds(CorrectOptionIdsJson);

    private static IReadOnlyList<Guid> DeserializeIds(string json)
    {
        try { return System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(json) ?? []; }
        catch { return []; }
    }
}
