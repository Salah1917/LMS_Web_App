using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Quizzes.Domain;

public enum QuizQuestionType { SingleChoice, MultipleChoice, TrueFalse }
public enum ShowAnswersAfter { Always, AfterPass, Never }

public sealed class Quiz : AggregateRoot<Guid>
{
    private readonly List<QuizVersion> _versions = new();
    private Quiz() : base(Guid.Empty) { }
    private Quiz(Guid id, Guid courseId, Guid? lessonId, string title, Guid instructorId, DateTimeOffset now) : base(id)
    {
        CourseId = courseId; LessonId = lessonId; Title = title; InstructorId = instructorId; CreatedAt = now; UpdatedAt = now;
    }

    public Guid CourseId { get; private set; }
    public Guid? LessonId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public Guid InstructorId { get; private set; }
    public int LatestVersionNumber { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<QuizVersion> Versions => _versions.AsReadOnly();

    public static Result<Quiz> Create(Guid courseId, Guid? lessonId, string title, Guid instructorId, IClock clock)
    {
        if (courseId == Guid.Empty) return Fail<Quiz>("course_id_required", "A course id is required.");
        if (instructorId == Guid.Empty) return Fail<Quiz>("instructor_id_required", "An instructor id is required.");
        if (string.IsNullOrWhiteSpace(title)) return Fail<Quiz>("title_required", "A title is required.");
        title = title.Trim();
        if (title.Length > 200) return Fail<Quiz>("title_too_long", "Title cannot exceed 200 characters.");
        return Result<Quiz>.Success(new Quiz(Guid.NewGuid(), courseId, lessonId, title, instructorId, clock.UtcNow));
    }

    public Result Update(string title, IClock clock)
    {
        if (string.IsNullOrWhiteSpace(title)) return Fail("title_required", "A title is required.");
        title = title.Trim();
        if (title.Length > 200) return Fail("title_too_long", "Title cannot exceed 200 characters.");
        Title = title; UpdatedAt = clock.UtcNow; return Result.Success();
    }

    public QuizVersion AddVersion(QuizSettings settings, IClock clock)
    {
        LatestVersionNumber++;
        var version = QuizVersion.Create(this, LatestVersionNumber, settings, clock);
        _versions.Add(version);
        UpdatedAt = clock.UtcNow;
        return version;
    }

    public QuizVersion? LatestVersion() => _versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();

    private static Result<T> Fail<T>(string code, string message) => Result<T>.Failure(new Error(code, message, ErrorType.Validation));
    private static Result Fail(string code, string message) => Result.Failure(new Error(code, message, ErrorType.Validation));
}

public sealed record QuizSettings(int PassPercent, int? TimeLimitMinutes, int MaxAttempts, bool ShuffleQuestions, bool ShuffleOptions, ShowAnswersAfter ShowAnswersAfter)
{
    public static Result<QuizSettings> Create(int passPercent, int? timeLimitMinutes, int maxAttempts, bool shuffleQuestions, bool shuffleOptions, ShowAnswersAfter showAnswersAfter)
    {
        if (passPercent < 0 || passPercent > 100) return Result<QuizSettings>.Failure(new Error("pass_percent_invalid", "Pass percent must be between 0 and 100.", ErrorType.Validation));
        if (timeLimitMinutes is <= 0) return Result<QuizSettings>.Failure(new Error("time_limit_invalid", "Time limit must be greater than zero.", ErrorType.Validation));
        if (maxAttempts <= 0) return Result<QuizSettings>.Failure(new Error("max_attempts_invalid", "Max attempts must be greater than zero.", ErrorType.Validation));
        return Result<QuizSettings>.Success(new QuizSettings(passPercent, timeLimitMinutes, maxAttempts, shuffleQuestions, shuffleOptions, showAnswersAfter));
    }
}

public sealed class QuizVersion : Entity<Guid>
{
    private readonly List<Question> _questions = new();
    private QuizVersion() : base(Guid.Empty) { }
    internal QuizVersion(Guid id, Guid quizId, int versionNumber, QuizSettings settings, DateTimeOffset now) : base(id)
    {
        QuizId = quizId; VersionNumber = versionNumber; PassPercent = settings.PassPercent; TimeLimitMinutes = settings.TimeLimitMinutes; MaxAttempts = settings.MaxAttempts;
        ShuffleQuestions = settings.ShuffleQuestions; ShuffleOptions = settings.ShuffleOptions; ShowAnswersAfter = settings.ShowAnswersAfter; CreatedAt = now; UpdatedAt = now;
    }

    public Guid QuizId { get; private set; }
    public int VersionNumber { get; private set; }
    public int PassPercent { get; private set; }
    public int? TimeLimitMinutes { get; private set; }
    public int MaxAttempts { get; private set; }
    public bool ShuffleQuestions { get; private set; }
    public bool ShuffleOptions { get; private set; }
    public ShowAnswersAfter ShowAnswersAfter { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<Question> Questions => _questions.AsReadOnly();

    internal static QuizVersion Create(Quiz quiz, int versionNumber, QuizSettings settings, IClock clock)
        => new(Guid.NewGuid(), quiz.Id, versionNumber, settings, clock.UtcNow);

    public QuizSettings Settings => new(PassPercent, TimeLimitMinutes, MaxAttempts, ShuffleQuestions, ShuffleOptions, ShowAnswersAfter);

    public void UpdateSettings(QuizSettings settings, IClock clock)
    {
        PassPercent = settings.PassPercent; TimeLimitMinutes = settings.TimeLimitMinutes; MaxAttempts = settings.MaxAttempts;
        ShuffleQuestions = settings.ShuffleQuestions; ShuffleOptions = settings.ShuffleOptions; ShowAnswersAfter = settings.ShowAnswersAfter; UpdatedAt = clock.UtcNow;
    }

    public Result<Question> AddQuestion(QuizQuestionType type, string text, int points, int sortOrder, IEnumerable<(string Text, bool IsCorrect)> options, IClock clock, bool partialCredit = false)
    {
        var questionResult = Question.Create(Id, type, text, points, sortOrder, options, clock, partialCredit);
        if (!questionResult.IsSuccess) return questionResult;
        _questions.Add(questionResult.Value);
        UpdatedAt = clock.UtcNow;
        return questionResult;
    }

    public Result<Question> UpdateQuestion(Guid questionId, QuizQuestionType type, string text, int points, int sortOrder, IEnumerable<(string Text, bool IsCorrect)> options, IClock clock, bool partialCredit = false)
    {
        var question = _questions.FirstOrDefault(q => q.Id == questionId);
        if (question is null) return Result<Question>.Failure(new Error("question_not_found", "The question was not found.", ErrorType.NotFound));
        var result = question.Update(type, text, points, sortOrder, options, clock, partialCredit);
        if (!result.IsSuccess) return Result<Question>.Failure(result.Error!);
        UpdatedAt = clock.UtcNow;
        return Result<Question>.Success(question);
    }

    public Result DeleteQuestion(Guid questionId, IClock clock)
    {
        var question = _questions.FirstOrDefault(q => q.Id == questionId);
        if (question is null) return Result.Failure(new Error("question_not_found", "The question was not found.", ErrorType.NotFound));
        _questions.Remove(question);
        UpdatedAt = clock.UtcNow;
        return Result.Success();
    }

    public Question? FindQuestion(Guid questionId) => _questions.FirstOrDefault(q => q.Id == questionId);
}
