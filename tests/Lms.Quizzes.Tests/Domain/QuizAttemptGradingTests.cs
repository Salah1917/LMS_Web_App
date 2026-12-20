using Lms.Modules.Quizzes.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Quizzes.Tests.Domain;

public class QuizAttemptGradingTests
{
    private static readonly IClock Clock = new FixedClock();

    [Fact]
    public void Submit_grades_all_or_nothing_and_records_persisted_order()
    {
        var quiz = Quiz.Create(Guid.NewGuid(), Guid.NewGuid(), "Quiz", Guid.NewGuid(), Clock).Value;
        var version = quiz.AddVersion(new QuizSettings(70, null, 3, true, true, ShowAnswersAfter.AfterPass), Clock);
        var q1 = version.AddQuestion(QuizQuestionType.SingleChoice, "Q1", 2, 0, [("A", true), ("B", false)], Clock).Value;
        var q2 = version.AddQuestion(QuizQuestionType.MultipleChoice, "Q2", 3, 1, [("X", true), ("Y", true), ("Z", false)], Clock).Value;
        var order = new[] { q2.Id, q1.Id };
        var optionOrder = new Dictionary<Guid, IReadOnlyList<Guid>>
        {
            [q1.Id] = q1.Options.OrderByDescending(o => o.SortOrder).Select(o => o.Id).ToList(),
            [q2.Id] = q2.Options.OrderByDescending(o => o.SortOrder).Select(o => o.Id).ToList()
        };
        var attempt = QuizAttempt.Start(quiz, version, Guid.NewGuid(), Clock.UtcNow, order, optionOrder).Value;

        var submit = attempt.Submit(version,
        [
            (q1.Id, [q1.Options.First(o => o.IsCorrect).Id]),
            (q2.Id, [q2.Options.First(o => o.IsCorrect).Id])
        ], Clock.UtcNow);

        Assert.True(submit.IsSuccess);
        Assert.Equal(2, attempt.Score);
        Assert.Equal(5, attempt.MaxScore);
        Assert.Equal(40m, attempt.ScorePercent);
        Assert.False(attempt.Passed);
        Assert.Equal(order, attempt.GetShuffledQuestionIds());
        Assert.False(attempt.TimedOut);
    }

    [Fact]
    public void Submit_twice_is_conflict()
    {
        var quiz = Quiz.Create(Guid.NewGuid(), Guid.NewGuid(), "Quiz", Guid.NewGuid(), Clock).Value;
        var version = quiz.AddVersion(new QuizSettings(60, null, 3, false, false, ShowAnswersAfter.Always), Clock);
        var q = version.AddQuestion(QuizQuestionType.TrueFalse, "Q", 1, 0, [("True", true), ("False", false)], Clock).Value;
        var attempt = QuizAttempt.Start(quiz, version, Guid.NewGuid(), Clock.UtcNow, [q.Id], new Dictionary<Guid, IReadOnlyList<Guid>>()).Value;
        var answers = new (Guid QuestionId, IReadOnlyList<Guid> SelectedOptionIds)[]
        {
            (q.Id, new[] { q.Options.First(o => o.IsCorrect).Id })
        };
        Assert.True(attempt.Submit(version, answers, Clock.UtcNow).IsSuccess);

        var second = attempt.Submit(version, answers, Clock.UtcNow);

        Assert.False(second.IsSuccess);
        Assert.Equal("attempt_already_submitted", second.Error!.Code);
    }

    [Fact]
    public void AddVersion_creates_a_new_version_with_updated_settings()
    {
        var quiz = Quiz.Create(Guid.NewGuid(), Guid.NewGuid(), "Quiz", Guid.NewGuid(), Clock).Value;
        var v1 = quiz.AddVersion(new QuizSettings(60, null, 3, false, false, ShowAnswersAfter.Never), Clock);
        v1.AddQuestion(QuizQuestionType.SingleChoice, "Q", 1, 0, [("A", true), ("B", false)], Clock);

        var v2 = quiz.AddVersion(new QuizSettings(80, null, 3, false, false, ShowAnswersAfter.Never), Clock);

        Assert.Equal(2, v2.VersionNumber);
        Assert.Equal(80, v2.PassPercent);
        Assert.Equal(2, quiz.Versions.Count);
        Assert.Single(v1.Questions);
        Assert.Empty(v2.Questions);
    }

    [Fact]
    public void Multiple_choice_partial_credit_awards_proportional_points()
    {
        var quiz = Quiz.Create(Guid.NewGuid(), Guid.NewGuid(), "Quiz", Guid.NewGuid(), Clock).Value;
        var version = quiz.AddVersion(new QuizSettings(60, null, 3, false, false, ShowAnswersAfter.Always), Clock);
        var q = version.AddQuestion(QuizQuestionType.MultipleChoice, "Q", 4, 0,
            [("A", true), ("B", true), ("C", false), ("D", false)], Clock, partialCredit: true).Value;
        var attempt = QuizAttempt.Start(quiz, version, Guid.NewGuid(), Clock.UtcNow, [q.Id], new Dictionary<Guid, IReadOnlyList<Guid>>()).Value;

        var submit = attempt.Submit(version,
            new (Guid QuestionId, IReadOnlyList<Guid> SelectedOptionIds)[]
            {
                (q.Id,
                [
                    q.Options.First(o => o.Text == "A").Id,
                    q.Options.First(o => o.Text == "B").Id,
                    q.Options.First(o => o.Text == "C").Id
                ])
            }, Clock.UtcNow);

        Assert.True(submit.IsSuccess);
        // Both correct options selected (2/2) minus one incorrect (1/2) => half of 4 points = 2.
        Assert.Equal(2, attempt.Score);
        Assert.False(attempt.Answers.First().IsCorrect);
    }

    [Fact]
    public void Partial_credit_is_rejected_for_non_multiple_choice()
    {
        var quiz = Quiz.Create(Guid.NewGuid(), Guid.NewGuid(), "Quiz", Guid.NewGuid(), Clock).Value;
        var version = quiz.AddVersion(new QuizSettings(60, null, 3, false, false, ShowAnswersAfter.Always), Clock);

        var result = version.AddQuestion(QuizQuestionType.SingleChoice, "Q", 1, 0,
            [("A", true), ("B", false)], Clock, partialCredit: true);

        Assert.False(result.IsSuccess);
        Assert.Equal("partial_credit_not_supported", result.Error!.Code);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    }
}
