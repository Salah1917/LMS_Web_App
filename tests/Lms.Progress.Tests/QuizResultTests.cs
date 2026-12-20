using Lms.Modules.Progress.Domain;

namespace Lms.Progress.Tests;

public sealed class QuizResultTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid CourseId = Guid.NewGuid();
    private static readonly Guid QuizId = Guid.NewGuid();

    [Fact]
    public void Create_validates_scores()
    {
        Assert.False(QuizResult.Create(UserId, CourseId, QuizId, -1, 10, null).IsSuccess);
        Assert.False(QuizResult.Create(UserId, CourseId, QuizId, 11, 10, null).IsSuccess);
        Assert.False(QuizResult.Create(UserId, CourseId, QuizId, 0, 0, null).IsSuccess);
        Assert.True(QuizResult.Create(UserId, CourseId, QuizId, 0, 10, null).IsSuccess);
        Assert.True(QuizResult.Create(UserId, CourseId, QuizId, 10, 10, null).IsSuccess);
    }

    [Fact]
    public void Record_result_updates_the_latest_score()
    {
        var result = QuizResult.Create(UserId, CourseId, QuizId, 8, 10, null).Value;

        var update = result.RecordResult(9, 10);

        Assert.True(update.IsSuccess);
        Assert.Equal(9, result.Score);
        Assert.Equal(10, result.MaxScore);
        Assert.True(result.CompletedAt > DateTimeOffset.UnixEpoch);
    }

    [Fact]
    public void Record_result_rejects_invalid_scores()
    {
        var result = QuizResult.Create(UserId, CourseId, QuizId, 8, 10, null).Value;

        Assert.False(result.RecordResult(11, 10).IsSuccess);
        Assert.False(result.RecordResult(0, 0).IsSuccess);
        Assert.Equal(8, result.Score);
    }
}