using Lms.Modules.Quizzes.Contracts;
using Lms.Modules.Quizzes.Data;
using Lms.Modules.Quizzes.Domain;
using Lms.Modules.Quizzes.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Quizzes.Services;

public sealed class QuizzesManager(
    IQuizRepository repository,
    IQuizLessonAccess access,
    IQuizLessonCompletion lessonCompletion,
    IPublisher publisher,
    IClock clock,
    ILogger<QuizzesManager> logger) : IQuizzesApi
{
    public async Task<Result<QuizResponse>> CreateQuizAsync(Guid instructorId, CreateQuizRequest request, CancellationToken cancellationToken = default)
    {
        if (!await access.IsInstructorOwnerAsync(instructorId, request.CourseId, cancellationToken))
            return Fail<QuizResponse>("not_course_owner", "You do not own this course.", ErrorType.Forbidden);

        var settings = ToSettings(request.Settings);
        if (!settings.IsSuccess) return Fail<QuizResponse>(settings.Error!);

        var quizResult = Quiz.Create(request.CourseId, request.LessonId, request.Title, instructorId, clock);
        if (!quizResult.IsSuccess) return Fail<QuizResponse>(quizResult.Error!);

        var quiz = quizResult.Value;
        quiz.AddVersion(settings.Value, clock);
        await repository.AddQuizAsync(quiz, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Quiz {QuizId} created for course {CourseId} by instructor {InstructorId}", quiz.Id, quiz.CourseId, instructorId);
        return Success(MapQuiz(quiz));
    }

    public async Task<Result<QuizResponse>> GetQuizForInstructorAsync(Guid instructorId, Guid quizId, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<QuizResponse>("quiz_not_found", "The quiz was not found.");
        if (quiz.InstructorId != instructorId) return Fail<QuizResponse>("not_course_owner", "You do not own this quiz.", ErrorType.Forbidden);
        return Success(MapQuiz(quiz));
    }

    public async Task<Result<QuizResponse>> UpdateQuizAsync(Guid instructorId, Guid quizId, UpdateQuizRequest request, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<QuizResponse>("quiz_not_found", "The quiz was not found.");
        if (quiz.InstructorId != instructorId) return Fail<QuizResponse>("not_course_owner", "You do not own this quiz.", ErrorType.Forbidden);

        var settings = ToSettings(request.Settings);
        if (!settings.IsSuccess) return Fail<QuizResponse>(settings.Error!);

        var rename = quiz.Update(request.Title, clock);
        if (!rename.IsSuccess) return Fail<QuizResponse>(rename.Error!);

        var latest = quiz.LatestVersion();
        if (latest is null)
        {
            quiz.AddVersion(settings.Value, clock);
        }
        else
        {
            var attempts = await repository.GetAttemptsForQuizAsync(quizId, cancellationToken);
            var hasAttempts = attempts.Any(a => a.QuizVersionId == latest.Id);
            if (!hasAttempts)
            {
                latest.UpdateSettings(settings.Value, clock);
            }
            else
            {
                var newVersion = quiz.AddVersion(settings.Value, clock);
                CopyQuestions(latest, newVersion);
                logger.LogInformation("Quiz {QuizId} versioned to {Version} because attempts exist", quiz.Id, newVersion.VersionNumber);
            }
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Success(MapQuiz(quiz));
    }

    public async Task<Result<QuizQuestionDto>> AddQuestionAsync(Guid instructorId, Guid quizId, CreateQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<QuizQuestionDto>("quiz_not_found", "The quiz was not found.");
        if (quiz.InstructorId != instructorId) return Fail<QuizQuestionDto>("not_course_owner", "You do not own this quiz.", ErrorType.Forbidden);

        var version = await EnsureEditableVersionAsync(quiz, cancellationToken);
        if (!version.IsSuccess) return Fail<QuizQuestionDto>(version.Error!);

        var result = version.Value.AddQuestion(MapType(request.Type), request.Text, request.Points, request.SortOrder, request.Options.Select(o => (o.Text, o.IsCorrect)), clock, request.PartialCredit);
        if (!result.IsSuccess) return Fail<QuizQuestionDto>(result.Error!);
        await repository.SaveChangesAsync(cancellationToken);
        return Success(MapQuestion(result.Value, includeCorrect: true));
    }

    public async Task<Result<QuizQuestionDto>> UpdateQuestionAsync(Guid instructorId, Guid quizId, Guid questionId, UpdateQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<QuizQuestionDto>("quiz_not_found", "The quiz was not found.");
        if (quiz.InstructorId != instructorId) return Fail<QuizQuestionDto>("not_course_owner", "You do not own this quiz.", ErrorType.Forbidden);

        var version = await EnsureEditableVersionAsync(quiz, cancellationToken);
        if (!version.IsSuccess) return Fail<QuizQuestionDto>(version.Error!);

        var result = version.Value.UpdateQuestion(questionId, MapType(request.Type), request.Text, request.Points, request.SortOrder, request.Options.Select(o => (o.Text, o.IsCorrect)), clock, request.PartialCredit);
        if (!result.IsSuccess) return Fail<QuizQuestionDto>(result.Error!);
        await repository.SaveChangesAsync(cancellationToken);
        return Success(MapQuestion(result.Value, includeCorrect: true));
    }

    public async Task<Result> DeleteQuestionAsync(Guid instructorId, Guid quizId, Guid questionId, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return Fail("quiz_not_found", "The quiz was not found.", ErrorType.NotFound);
        if (quiz.InstructorId != instructorId) return Fail("not_course_owner", "You do not own this quiz.", ErrorType.Forbidden);

        var version = await EnsureEditableVersionAsync(quiz, cancellationToken);
        if (!version.IsSuccess) return Result.Failure(version.Error!);
        var result = version.Value.DeleteQuestion(questionId, clock);
        if (!result.IsSuccess) return result;
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<QuizResultsResponse>> GetQuizResultsAsync(Guid instructorId, Guid quizId, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<QuizResultsResponse>("quiz_not_found", "The quiz was not found.");
        if (quiz.InstructorId != instructorId) return Fail<QuizResultsResponse>("not_course_owner", "You do not own this quiz.", ErrorType.Forbidden);

        var attempts = (await repository.GetAttemptsForQuizAsync(quizId, cancellationToken)).Where(a => a.Status == QuizAttemptStatus.Submitted).ToList();
        var allQuestions = quiz.Versions.SelectMany(v => v.Questions).ToDictionary(q => q.Id, q => q);
        var byQuestion = attempts.SelectMany(a => a.Answers).GroupBy(a => a.QuestionId)
            .Select(g =>
            {
                allQuestions.TryGetValue(g.Key, out var q);
                var count = g.Count();
                var correct = g.Count(x => x.IsCorrect);
                return new QuestionStatsDto(g.Key, q?.Text ?? "Question", count, correct, count == 0 ? 0m : Math.Round((decimal)correct / count * 100m, 2));
            }).OrderBy(x => x.Text).ToList();

        var students = attempts.GroupBy(a => a.UserId).Select(g =>
        {
            var count = g.Count();
            var best = g.Max(x => x.ScorePercent);
            var avg = Math.Round(g.Average(x => x.ScorePercent), 2);
            var passed = g.Any(x => x.Passed);
            return new StudentQuizResultDto(g.Key, count, best, avg, passed);
        }).OrderBy(s => s.StudentId).ToList();

        var avgScore = attempts.Count == 0 ? (decimal?)null : Math.Round(attempts.Average(a => a.ScorePercent), 2);
        var passRate = attempts.Count == 0 ? 0m : Math.Round((decimal)attempts.Count(a => a.Passed) / attempts.Count * 100m, 2);
        return Success(new QuizResultsResponse(quiz.Id, quiz.Title, attempts.Count, students.Count, avgScore, passRate, students, byQuestion));
    }

    public async Task<Result<StartAttemptResponse>> StartAttemptAsync(Guid studentId, Guid quizId, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<StartAttemptResponse>("quiz_not_found", "The quiz was not found.");
        if (!await access.CanAccessCourseAsync(studentId, quiz.CourseId, cancellationToken))
            return Fail<StartAttemptResponse>("not_enrolled", "You do not have access to this course.", ErrorType.Forbidden);

        var version = quiz.LatestVersion();
        if (version is null) return NotFound<StartAttemptResponse>("quiz_version_not_found", "The quiz has no published version.");

        var now = clock.UtcNow;
        var inProgress = await repository.FindInProgressAttemptAsync(quizId, studentId, cancellationToken);
        if (inProgress is not null)
        {
            var expired = inProgress.ExpiresAt.HasValue && now > inProgress.ExpiresAt.Value.AddSeconds(30);
            if (!expired)
            {
                logger.LogInformation("Resuming quiz attempt {AttemptId} for quiz {QuizId} and user {UserId}", inProgress.Id, quizId, studentId);
                return Success(MapStartAttempt(version, inProgress, resumed: true));
            }
        }

        var attemptCount = await repository.CountAttemptsAsync(quizId, studentId, cancellationToken);
        if (attemptCount >= version.MaxAttempts)
        {
            return Result<StartAttemptResponse>.Failure(new Error(
                "max_attempts_reached",
                "Maximum attempts reached for this quiz.",
                ErrorType.Forbidden,
                new Dictionary<string, object?> { ["attempts_used"] = attemptCount, ["max_attempts"] = version.MaxAttempts }));
        }

        var questionOrder = version.Questions.OrderBy(q => q.SortOrder).ThenBy(q => q.Id).Select(q => q.Id).ToList();
        if (version.ShuffleQuestions)
            questionOrder = questionOrder.OrderBy(_ => Guid.NewGuid()).ToList();

        var optionOrder = new Dictionary<Guid, IReadOnlyList<Guid>>();
        foreach (var q in version.Questions)
        {
            var ids = q.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id).Select(o => o.Id).ToList();
            if (version.ShuffleOptions) ids = ids.OrderBy(_ => Guid.NewGuid()).ToList();
            optionOrder[q.Id] = ids;
        }

        var attemptResult = QuizAttempt.Start(quiz, version, studentId, now, questionOrder, optionOrder);
        if (!attemptResult.IsSuccess) return Fail<StartAttemptResponse>(attemptResult.Error!);
        await repository.AddAttemptAsync(attemptResult.Value, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Started quiz attempt {AttemptId} for quiz {QuizId} user {UserId}", attemptResult.Value.Id, quizId, studentId);
        return Success(MapStartAttempt(version, attemptResult.Value, resumed: false));
    }

    public async Task<Result<AttemptResultResponse>> SubmitAttemptAsync(Guid studentId, Guid attemptId, SubmitAttemptRequest request, CancellationToken cancellationToken = default)
    {
        var attempt = await repository.FindAttemptAsync(attemptId, cancellationToken);
        if (attempt is null) return NotFound<AttemptResultResponse>("attempt_not_found", "The attempt was not found.");
        if (attempt.UserId != studentId) return Fail<AttemptResultResponse>("not_attempt_owner", "You do not own this attempt.", ErrorType.Forbidden);

        var version = await repository.FindVersionByIdAsync(attempt.QuizVersionId, cancellationToken);
        if (version is null) return NotFound<AttemptResultResponse>("quiz_version_not_found", "The quiz version was not found.");

        var now = clock.UtcNow;
        var submit = attempt.Submit(version, request.Answers.Select(a => (a.QuestionId, (IReadOnlyList<Guid>)a.SelectedOptionIds.ToList())).ToList(), now, TimeSpan.FromSeconds(30));
        if (!submit.IsSuccess) return Fail<AttemptResultResponse>(submit.Error!);

        await repository.SaveChangesAsync(cancellationToken);

        await publisher.Publish(new QuizSubmitted(
            attempt.Id,
            attempt.UserId,
            attempt.CourseId,
            attempt.LessonId,
            attempt.QuizId,
            attempt.Score,
            attempt.MaxScore,
            attempt.SubmittedAt ?? now), cancellationToken);

        if (attempt.Passed && attempt.LessonId.HasValue)
        {
            await lessonCompletion.CompleteLessonAsync(attempt.UserId, attempt.LessonId.Value, cancellationToken);
        }

        logger.LogInformation("Quiz attempt {AttemptId} submitted for quiz {QuizId} by user {UserId} (score={Score}/{MaxScore}, passed={Passed}, timedOut={TimedOut})",
            attempt.Id, attempt.QuizId, attempt.UserId, attempt.Score, attempt.MaxScore, attempt.Passed, attempt.TimedOut);

        return Success(MapAttemptResult(version, attempt));
    }

    public async Task<Result<IReadOnlyList<AttemptSummaryResponse>>> GetMyAttemptsAsync(Guid studentId, Guid quizId, CancellationToken cancellationToken = default)
    {
        var quiz = await repository.FindQuizAsync(quizId, cancellationToken);
        if (quiz is null) return NotFound<IReadOnlyList<AttemptSummaryResponse>>("quiz_not_found", "The quiz was not found.");
        if (!await access.CanAccessCourseAsync(studentId, quiz.CourseId, cancellationToken))
            return Fail<IReadOnlyList<AttemptSummaryResponse>>("not_enrolled", "You do not have access to this course.", ErrorType.Forbidden);

        var quizFull = await repository.FindQuizWithLatestVersionAsync(quizId, cancellationToken);
        var versionMap = quizFull?.Versions.ToDictionary(v => v.Id, v => v.VersionNumber) ?? new Dictionary<Guid, int>();
        var attempts = await repository.GetAttemptsForUserAsync(quizId, studentId, cancellationToken);
        var list = attempts.Where(a => a.Status == QuizAttemptStatus.Submitted)
            .Select(a => new AttemptSummaryResponse(a.Id, versionMap.GetValueOrDefault(a.QuizVersionId), a.Score, a.MaxScore, a.ScorePercent, a.Passed, a.StartedAt, a.SubmittedAt ?? a.StartedAt, a.TimedOut))
            .ToList();
        return Success<IReadOnlyList<AttemptSummaryResponse>>(list);
    }

    public async Task<Result> EnsureRequiredQuizzesPassedAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var quizIds = await repository.GetQuizIdsByCourseAsync(courseId, cancellationToken);
        foreach (var quizId in quizIds)
        {
            var attempts = await repository.GetAttemptsForUserAsync(quizId, studentId, cancellationToken);
            if (!attempts.Any(a => a.Status == QuizAttemptStatus.Submitted && a.Passed))
            {
                return Fail("required_quiz_not_passed", "A required quiz has not been passed.", ErrorType.Forbidden);
            }
        }
        return Result.Success();
    }

    private async Task<Result<QuizVersion>> EnsureEditableVersionAsync(Quiz quiz, CancellationToken cancellationToken)
    {
        var latest = quiz.LatestVersion();
        if (latest is null) return Result<QuizVersion>.Failure(new Error("quiz_version_not_found", "The quiz has no version.", ErrorType.NotFound));
        var attempts = await repository.GetAttemptsForQuizAsync(quiz.Id, cancellationToken);
        if (!attempts.Any(a => a.QuizVersionId == latest.Id))
            return Result<QuizVersion>.Success(latest);

        var newVersion = quiz.AddVersion(latest.Settings, clock);
        CopyQuestions(latest, newVersion);
        logger.LogInformation("Quiz {QuizId} versioned to {Version} before question edit because attempts exist", quiz.Id, newVersion.VersionNumber);
        return Result<QuizVersion>.Success(newVersion);
    }

    private void CopyQuestions(QuizVersion source, QuizVersion target)
    {
        foreach (var q in source.Questions.OrderBy(q => q.SortOrder).ThenBy(q => q.Id))
        {
            var opts = q.Options.OrderBy(o => o.SortOrder).Select(o => (o.Text, o.IsCorrect));
            var add = target.AddQuestion(q.Type, q.Text, q.Points, q.SortOrder, opts, clock, q.PartialCredit);
            if (!add.IsSuccess)
                throw new InvalidOperationException($"Failed to copy quiz question: {add.Error!.Code}");
        }
    }

    private static Result<QuizSettings> ToSettings(QuizSettingsDto dto)
        => QuizSettings.Create(dto.PassPercent, dto.TimeLimitMinutes, dto.MaxAttempts, dto.ShuffleQuestions, dto.ShuffleOptions, MapShow(dto.ShowAnswersAfter));

    private static QuizSettingsDto MapSettings(QuizVersion version) =>
        new(version.PassPercent, version.TimeLimitMinutes, version.MaxAttempts, version.ShuffleQuestions, version.ShuffleOptions, MapShow(version.ShowAnswersAfter));

    private static QuizResponse MapQuiz(Quiz quiz)
    {
        var version = quiz.LatestVersion() ?? throw new InvalidOperationException("Quiz has no version.");
        return new QuizResponse(quiz.Id, quiz.CourseId, quiz.LessonId, quiz.Title, version.VersionNumber, MapSettings(version),
            version.Questions.OrderBy(q => q.SortOrder).ThenBy(q => q.Id).Select(q => MapQuestion(q, includeCorrect: true)).ToList(), quiz.CreatedAt, quiz.UpdatedAt);
    }

    private static QuizQuestionDto MapQuestion(Question q, bool includeCorrect) =>
        new(q.Id, MapType(q.Type), q.Text, q.Points, q.SortOrder, q.PartialCredit,
            q.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id).Select(o => new QuizOptionDto(o.Id, o.Text, includeCorrect ? o.IsCorrect : null)).ToList());

    private static StartAttemptResponse MapStartAttempt(QuizVersion version, QuizAttempt attempt, bool resumed)
    {
        var qOrder = attempt.GetShuffledQuestionIds();
        var optionOrder = attempt.GetShuffledOptionIdsByQuestion();
        var questionsById = version.Questions.ToDictionary(q => q.Id);
        var orderedQuestions = (qOrder.Count > 0 ? qOrder.Where(questionsById.ContainsKey).Select(id => questionsById[id]) : version.Questions.OrderBy(q => q.SortOrder).ThenBy(q => q.Id))
            .Select(q =>
            {
                var oIds = optionOrder.TryGetValue(q.Id, out var ids) ? ids : q.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id).Select(o => o.Id).ToList();
                var optsById = q.Options.ToDictionary(o => o.Id);
                var orderedOpts = oIds.Where(optsById.ContainsKey).Select(id => optsById[id]).Select(o => new AttemptOptionDto(o.Id, o.Text)).ToList();
                return new AttemptQuestionDto(q.Id, MapType(q.Type), q.Text, q.Points, q.SortOrder, orderedOpts);
            }).ToList();

        return new StartAttemptResponse(attempt.Id, attempt.QuizId, version.VersionNumber, attempt.StartedAt, attempt.ExpiresAt, resumed, orderedQuestions);
    }

    private static AttemptResultResponse MapAttemptResult(QuizVersion version, QuizAttempt attempt)
    {
        IReadOnlyList<AttemptAnswerResultDto>? answers = null;
        var show = version.ShowAnswersAfter;
        var canShow = show == Domain.ShowAnswersAfter.Always || (show == Domain.ShowAnswersAfter.AfterPass && attempt.Passed);
        if (canShow)
        {
            answers = attempt.Answers.Select(a => new AttemptAnswerResultDto(
                a.QuestionId,
                a.SelectedOptionIds(),
                a.CorrectOptionIds(),
                a.IsCorrect,
                a.PointsAwarded,
                a.PointsPossible)).ToList();
        }

        return new AttemptResultResponse(attempt.Id, attempt.QuizId, version.VersionNumber, attempt.Score, attempt.MaxScore, attempt.ScorePercent, attempt.Passed, attempt.PassPercentSnapshot, attempt.StartedAt, attempt.SubmittedAt ?? attempt.StartedAt, attempt.TimedOut, answers);
    }

    private static Domain.QuizQuestionType MapType(Contracts.QuizQuestionType type) => type switch
    {
        Contracts.QuizQuestionType.single_choice => Domain.QuizQuestionType.SingleChoice,
        Contracts.QuizQuestionType.multiple_choice => Domain.QuizQuestionType.MultipleChoice,
        Contracts.QuizQuestionType.true_false => Domain.QuizQuestionType.TrueFalse,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static Contracts.QuizQuestionType MapType(Domain.QuizQuestionType type) => type switch
    {
        Domain.QuizQuestionType.SingleChoice => Contracts.QuizQuestionType.single_choice,
        Domain.QuizQuestionType.MultipleChoice => Contracts.QuizQuestionType.multiple_choice,
        Domain.QuizQuestionType.TrueFalse => Contracts.QuizQuestionType.true_false,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static Domain.ShowAnswersAfter MapShow(Contracts.ShowAnswersAfter value) => value switch
    {
        Contracts.ShowAnswersAfter.always => Domain.ShowAnswersAfter.Always,
        Contracts.ShowAnswersAfter.after_pass => Domain.ShowAnswersAfter.AfterPass,
        Contracts.ShowAnswersAfter.never => Domain.ShowAnswersAfter.Never,
        _ => Domain.ShowAnswersAfter.Never
    };

    private static Contracts.ShowAnswersAfter MapShow(Domain.ShowAnswersAfter value) => value switch
    {
        Domain.ShowAnswersAfter.Always => Contracts.ShowAnswersAfter.always,
        Domain.ShowAnswersAfter.AfterPass => Contracts.ShowAnswersAfter.after_pass,
        Domain.ShowAnswersAfter.Never => Contracts.ShowAnswersAfter.never,
        _ => Contracts.ShowAnswersAfter.never
    };

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);
    private static Result<T> Fail<T>(string code, string message, ErrorType type = ErrorType.Validation) => Result<T>.Failure(new Error(code, message, type));
    private static Result<T> NotFound<T>(string code, string message) => Result<T>.Failure(new Error(code, message, ErrorType.NotFound));
    private static Result<T> Success<T>(T value) => Result<T>.Success(value);

    private static Result Fail(string code, string message, ErrorType type = ErrorType.Validation) =>
        Result.Failure(new Error(code, message, type));
}
