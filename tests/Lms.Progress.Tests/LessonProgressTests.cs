using Lms.Modules.Progress.Domain;

namespace Lms.Progress.Tests;

public sealed class LessonProgressTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid LessonId = Guid.NewGuid();
    private static readonly Guid CourseId = Guid.NewGuid();

    [Fact]
    public void Create_rejects_empty_identifiers()
    {
        Assert.False(LessonProgress.Create(Guid.Empty, LessonId, CourseId, 100).IsSuccess);
        Assert.False(LessonProgress.Create(UserId, Guid.Empty, CourseId, 100).IsSuccess);
        Assert.False(LessonProgress.Create(UserId, LessonId, Guid.Empty, 100).IsSuccess);
    }

    [Fact]
    public void Create_rejects_invalid_durations()
    {
        Assert.False(LessonProgress.Create(UserId, LessonId, CourseId, -1).IsSuccess);
        Assert.False(LessonProgress.Create(UserId, LessonId, CourseId, double.NaN).IsSuccess);
        Assert.False(LessonProgress.Create(UserId, LessonId, CourseId, double.PositiveInfinity).IsSuccess);
        Assert.False(LessonProgress.Create(UserId, LessonId, CourseId, LessonProgress.MaxDurationSeconds + 1).IsSuccess);
    }

    [Fact]
    public void Update_position_below_threshold_does_not_complete()
    {
        var progress = CreateProgress(100);

        var result = progress.UpdatePosition(89.999);

        Assert.True(result.IsSuccess);
        Assert.False(progress.IsCompleted);
        Assert.Equal(89.999, progress.PositionSeconds);
        Assert.Null(progress.CompletedAt);
    }

    [Fact]
    public void Update_position_at_threshold_completes()
    {
        var progress = CreateProgress(100);

        var result = progress.UpdatePosition(90);

        Assert.True(result.IsSuccess);
        Assert.True(progress.IsCompleted);
        Assert.NotNull(progress.CompletedAt);
    }

    [Fact]
    public void Update_position_above_duration_clamps_and_completes()
    {
        var progress = CreateProgress(100);

        var result = progress.UpdatePosition(500);

        Assert.True(result.IsSuccess);
        Assert.Equal(100, progress.PositionSeconds);
        Assert.True(progress.IsCompleted);
    }

    [Fact]
    public void Update_position_rejects_negative_and_non_finite_values()
    {
        var progress = CreateProgress(100);

        Assert.False(progress.UpdatePosition(-1).IsSuccess);
        Assert.False(progress.UpdatePosition(double.NaN).IsSuccess);
        Assert.False(progress.UpdatePosition(double.PositiveInfinity).IsSuccess);
    }

    [Fact]
    public void Mark_complete_is_idempotent()
    {
        var progress = CreateProgress(100);

        Assert.True(progress.MarkComplete().IsSuccess);
        var completedAt = progress.CompletedAt;

        Assert.True(progress.MarkComplete().IsSuccess);
        Assert.Equal(completedAt, progress.CompletedAt);
    }

    [Fact]
    public void Mark_incomplete_clears_completion()
    {
        var progress = CreateProgress(100);
        Assert.True(progress.MarkComplete().IsSuccess);

        Assert.True(progress.MarkIncomplete().IsSuccess);
        Assert.False(progress.IsCompleted);
        Assert.Null(progress.CompletedAt);
    }

    [Fact]
    public void Mark_incomplete_when_already_incomplete_is_a_no_op()
    {
        var progress = CreateProgress(100);

        Assert.True(progress.MarkIncomplete().IsSuccess);
        Assert.False(progress.IsCompleted);
    }

    private static LessonProgress CreateProgress(double durationSeconds) =>
        LessonProgress.Create(UserId, LessonId, CourseId, durationSeconds).Value;
}