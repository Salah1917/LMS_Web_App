using Lms.Modules.Progress.Contracts;

namespace Lms.Progress.Tests;

public sealed class ProgressBufferingTests : ProgressTestBase
{
    private readonly ProgressApiFactory _factory = new(flushPositionsImmediately: false);

    protected override ProgressApiFactory Factory => _factory;

    [Fact]
    public async Task Position_is_buffered_until_flush()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await PutPositionAsync(client, lesson, 50);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

        var bufferedProgress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));
        Assert.Equal(0m, bufferedProgress.ProgressPercent);
        Assert.Empty(bufferedProgress.CompletedLessonIds);

        await Factory.Buffer.FlushAsync();

        var continueResponse = await ReadAsync<ContinueCourseResponse>(
            await client.GetAsync($"/api/courses/{courseId}/continue"));
        Assert.Equal(lesson, continueResponse.LessonId);
        Assert.Equal(50d, continueResponse.PositionSeconds);

        var flushedProgress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));
        Assert.Equal(0m, flushedProgress.ProgressPercent);
        Assert.Empty(flushedProgress.CompletedLessonIds);
    }

    [Fact]
    public async Task Buffered_position_auto_completes_at_90_percent_on_flush()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();
        var secondLesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1), (secondLesson, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await PutPositionAsync(client, lesson, 95);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(Factory.Events.LessonCompleted);

        await Factory.Buffer.FlushAsync();

        var progress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));
        Assert.Equal(50m, progress.ProgressPercent);
        Assert.Equal(new[] { lesson }, progress.CompletedLessonIds);
        Assert.Single(Factory.Events.LessonCompleted);
    }

    [Fact]
    public async Task Flush_coalesces_updates_for_the_same_lesson()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        await PutPositionAsync(client, lesson, 10);
        await PutPositionAsync(client, lesson, 20);

        await Factory.Buffer.FlushAsync();

        var continueResponse = await ReadAsync<ContinueCourseResponse>(
            await client.GetAsync($"/api/courses/{courseId}/continue"));
        Assert.Equal(lesson, continueResponse.LessonId);
        Assert.Equal(20d, continueResponse.PositionSeconds);
    }
}