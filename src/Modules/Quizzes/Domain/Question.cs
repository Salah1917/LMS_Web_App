using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Quizzes.Domain;

public sealed class Question : Entity<Guid>
{
    private readonly List<Option> _options = new();
    private Question() : base(Guid.Empty) { }
    private Question(Guid id, Guid quizVersionId, QuizQuestionType type, string text, int points, int sortOrder, bool partialCredit, DateTimeOffset now) : base(id)
    {
        QuizVersionId = quizVersionId;
        Type = type;
        Text = text;
        Points = points;
        SortOrder = sortOrder;
        PartialCredit = partialCredit;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid QuizVersionId { get; private set; }
    public QuizQuestionType Type { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public int Points { get; private set; }
    public int SortOrder { get; private set; }
    public bool PartialCredit { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<Option> Options => _options.AsReadOnly();

    public static Result<Question> Create(Guid quizVersionId, QuizQuestionType type, string text, int points, int sortOrder, IEnumerable<(string Text, bool IsCorrect)> options, IClock clock, bool partialCredit = false)
    {
        if (partialCredit && type != QuizQuestionType.MultipleChoice)
            return Fail("partial_credit_not_supported", "Partial credit is only supported for multiple choice questions.");
        if (string.IsNullOrWhiteSpace(text))
            return Fail("question_text_required", "Question text is required.");
        text = text.Trim();
        if (text.Length > 2000)
            return Fail("question_text_too_long", "Question text cannot exceed 2000 characters.");
        if (points <= 0)
            return Fail("points_invalid", "Points must be greater than zero.");
        if (sortOrder < 0)
            return Fail("sort_order_invalid", "Sort order cannot be negative.");

        var optionList = options?.ToList() ?? [];
        if (optionList.Count < 2)
            return Fail("options_required", "At least two options are required.");
        if (optionList.Any(o => string.IsNullOrWhiteSpace(o.Text)))
            return Fail("option_text_required", "Option text is required.");
        if (optionList.Any(o => o.Text.Trim().Length > 500))
            return Fail("option_text_too_long", "Option text cannot exceed 500 characters.");

        var correctCount = optionList.Count(o => o.IsCorrect);
        switch (type)
        {
            case QuizQuestionType.SingleChoice:
                if (correctCount != 1)
                    return Fail("single_choice_requires_one_correct", "Single choice questions must have exactly one correct option.");
                break;
            case QuizQuestionType.MultipleChoice:
                if (correctCount < 1)
                    return Fail("multiple_choice_requires_correct", "Multiple choice questions must have at least one correct option.");
                break;
            case QuizQuestionType.TrueFalse:
                if (optionList.Count != 2)
                    return Fail("true_false_requires_two_options", "True/false questions must have exactly two options.");
                if (correctCount != 1)
                    return Fail("true_false_requires_one_correct", "True/false questions must have exactly one correct option.");
                break;
        }

        var now = clock.UtcNow;
        var q = new Question(Guid.NewGuid(), quizVersionId, type, text, points, sortOrder, partialCredit, now);
        var order = 0;
        foreach (var opt in optionList)
        {
            q._options.Add(Option.Create(q.Id, opt.Text.Trim(), opt.IsCorrect, order++, now));
        }
        return Result<Question>.Success(q);
    }

    internal Result Update(QuizQuestionType type, string text, int points, int sortOrder, IEnumerable<(string Text, bool IsCorrect)> options, IClock clock, bool partialCredit = false)
    {
        var rebuilt = Create(QuizVersionId, type, text, points, sortOrder, options, clock, partialCredit);
        if (!rebuilt.IsSuccess)
            return Result.Failure(rebuilt.Error!);

        Type = type;
        Text = rebuilt.Value.Text;
        Points = points;
        SortOrder = sortOrder;
        PartialCredit = partialCredit;
        UpdatedAt = clock.UtcNow;
        _options.Clear();
        foreach (var opt in rebuilt.Value._options.OrderBy(o => o.SortOrder))
        {
            _options.Add(Option.Create(Id, opt.Text, opt.IsCorrect, opt.SortOrder, UpdatedAt));
        }
        return Result.Success();
    }

    public IReadOnlyList<Guid> CorrectOptionIds() =>
        _options.Where(o => o.IsCorrect).OrderBy(o => o.SortOrder).Select(o => o.Id).ToList();

    private static Result<Question> Fail(string code, string message) =>
        Result<Question>.Failure(new Error(code, message, ErrorType.Validation));
}

public sealed class Option : Entity<Guid>
{
    private Option() : base(Guid.Empty) { }
    private Option(Guid id, Guid questionId, string text, bool isCorrect, int sortOrder, DateTimeOffset now) : base(id)
    {
        QuestionId = questionId;
        Text = text;
        IsCorrect = isCorrect;
        SortOrder = sortOrder;
        CreatedAt = now;
    }

    public Guid QuestionId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public int SortOrder { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    internal static Option Create(Guid questionId, string text, bool isCorrect, int sortOrder, DateTimeOffset now) =>
        new(Guid.NewGuid(), questionId, text, isCorrect, sortOrder, now);
}
