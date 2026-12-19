namespace Lms.Modules.Quizzes.Contracts;

public enum QuizQuestionType
{
    single_choice,
    multiple_choice,
    true_false
}

public enum ShowAnswersAfter
{
    always,
    after_pass,
    never
}

public sealed record QuizOptionDto(Guid Id, string Text, bool? IsCorrect = null);
public sealed record QuizQuestionDto(Guid Id, QuizQuestionType Type, string Text, int Points, int SortOrder, bool PartialCredit, IReadOnlyList<QuizOptionDto> Options);
public sealed record QuizSettingsDto(int PassPercent, int? TimeLimitMinutes, int MaxAttempts, bool ShuffleQuestions, bool ShuffleOptions, ShowAnswersAfter ShowAnswersAfter);
public sealed record QuizResponse(Guid Id, Guid CourseId, Guid? LessonId, string Title, int Version, QuizSettingsDto Settings, IReadOnlyList<QuizQuestionDto> Questions, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CreateQuizRequest(Guid CourseId, Guid? LessonId, string Title, QuizSettingsDto Settings);
public sealed record UpdateQuizRequest(string Title, QuizSettingsDto Settings);
public sealed record CreateQuestionRequest(QuizQuestionType Type, string Text, int Points, int SortOrder, IReadOnlyList<CreateOptionRequest> Options, bool PartialCredit = false);
public sealed record UpdateQuestionRequest(QuizQuestionType Type, string Text, int Points, int SortOrder, IReadOnlyList<CreateOptionRequest> Options, bool PartialCredit = false);
public sealed record CreateOptionRequest(string Text, bool IsCorrect);

public sealed record AttemptAnswerRequest(Guid QuestionId, IReadOnlyList<Guid> SelectedOptionIds);
public sealed record StartAttemptResponse(Guid AttemptId, Guid QuizId, int QuizVersion, DateTimeOffset StartedAt, DateTimeOffset? ExpiresAt, bool Resumed, IReadOnlyList<AttemptQuestionDto> Questions);
public sealed record AttemptQuestionDto(Guid Id, QuizQuestionType Type, string Text, int Points, int SortOrder, IReadOnlyList<AttemptOptionDto> Options);
public sealed record AttemptOptionDto(Guid Id, string Text);

public sealed record SubmitAttemptRequest(IReadOnlyList<AttemptAnswerRequest> Answers);
public sealed record AttemptResultResponse(
    Guid AttemptId,
    Guid QuizId,
    int QuizVersion,
    int Score,
    int MaxScore,
    decimal ScorePercent,
    bool Passed,
    int PassPercent,
    DateTimeOffset StartedAt,
    DateTimeOffset SubmittedAt,
    bool TimedOut,
    IReadOnlyList<AttemptAnswerResultDto>? Answers);

public sealed record AttemptAnswerResultDto(Guid QuestionId, IReadOnlyList<Guid> SelectedOptionIds, IReadOnlyList<Guid>? CorrectOptionIds, bool? IsCorrect, decimal PointsAwarded, int PointsPossible);
public sealed record AttemptSummaryResponse(Guid AttemptId, int QuizVersion, int Score, int MaxScore, decimal ScorePercent, bool Passed, DateTimeOffset StartedAt, DateTimeOffset SubmittedAt, bool TimedOut);

public sealed record QuizResultsResponse(Guid QuizId, string Title, int AttemptCount, int UniqueStudents, decimal? AverageScorePercent, decimal PassRate, IReadOnlyList<StudentQuizResultDto> Students, IReadOnlyList<QuestionStatsDto> Questions);
public sealed record StudentQuizResultDto(Guid StudentId, int AttemptCount, decimal? BestScorePercent, decimal? AverageScorePercent, bool Passed);
public sealed record QuestionStatsDto(Guid QuestionId, string Text, int AttemptCount, int CorrectCount, decimal CorrectRate);
