using Lms.Modules.Quizzes.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Quizzes.Tests.Domain;

public class QuizQuestionValidationTests
{
    private static readonly IClock Clock = new FixedClock();

    [Fact]
    public void Single_choice_without_exactly_one_correct_is_rejected()
    {
        var options = new[] { (Text: "A", IsCorrect: false), (Text: "B", IsCorrect: false) };
        var result = Question.Create(Guid.NewGuid(), QuizQuestionType.SingleChoice, "Q", 1, 0, options, Clock);

        Assert.False(result.IsSuccess);
        Assert.Equal("single_choice_requires_one_correct", result.Error!.Code);
    }

    [Fact]
    public void Multiple_choice_with_no_correct_option_is_rejected()
    {
        var options = new[] { (Text: "A", IsCorrect: false), (Text: "B", IsCorrect: false) };
        var result = Question.Create(Guid.NewGuid(), QuizQuestionType.MultipleChoice, "Q", 1, 0, options, Clock);

        Assert.False(result.IsSuccess);
        Assert.Equal("multiple_choice_requires_correct", result.Error!.Code);
    }

    [Fact]
    public void True_false_requires_exactly_two_options()
    {
        var options = new[]
        {
            (Text: "True", IsCorrect: true),
            (Text: "False", IsCorrect: false),
            (Text: "Maybe", IsCorrect: false)
        };
        var result = Question.Create(Guid.NewGuid(), QuizQuestionType.TrueFalse, "Q", 1, 0, options, Clock);

        Assert.False(result.IsSuccess);
        Assert.Equal("true_false_requires_two_options", result.Error!.Code);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    }
}
