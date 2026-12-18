using Lms.Modules.Progress;
using Lms.Modules.Progress.Contracts;
using Lms.Modules.Progress.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Progress.Tests;

public sealed class ProgressEndpointsTests : ProgressTestBase
{
    private readonly ProgressApiFactory _factory = new();

    protected override ProgressApiFactory Factory => _factory;

    [Fact]
    public async Task Complete_lesson_returns_progress_and_publishes_lesson_completed()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        SeedCourse(courseId, (first, 100, 1, 1), (second, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await client.PostAsync($"/api/lessons/{first}/complete", content: null);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync<LessonCompletionResponse>(response);
        Assert.True(body.Completed);
        Assert.Equal(first, body.LessonId);
        Assert.Equal(courseId, body.CourseId);
        Assert.Equal(50m, body.CourseProgressPercent);
        Assert.NotNull(body.CompletedAt);

        var published = Assert.Single(Factory.Events.LessonCompleted);
        Assert.Equal(userId, published.UserId);
        Assert.Equal(courseId, published.CourseId);
        Assert.Equal(first, published.LessonId);
        Assert.Equal(50m, published.CourseProgressPercent);
        Assert.Empty(Factory.Events.CourseCompleted);
    }

    [Fact]
    public async Task Complete_lesson_is_idempotent()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var first = await ReadAsync<LessonCompletionResponse>(
            await client.PostAsync($"/api/lessons/{lesson}/complete", content: null));
        var second = await ReadAsync<LessonCompletionResponse>(
            await client.PostAsync($"/api/lessons/{lesson}/complete", content: null));

        Assert.True(first.Completed);
        Assert.True(second.Completed);
        Assert.Equal(first.CourseProgressPercent, second.CourseProgressPercent);
        Assert.Equal(first.CompletedAt, second.CompletedAt);
        Assert.Single(Factory.Events.LessonCompleted);
    }

    [Fact]
    public async Task Uncomplete_lesson_reverts_progress()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        await client.PostAsync($"/api/lessons/{lesson}/complete", content: null);

        var response = await client.DeleteAsync($"/api/lessons/{lesson}/complete");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var body = await ReadAsync<LessonCompletionResponse>(response);
        Assert.False(body.Completed);
        Assert.Equal(0m, body.CourseProgressPercent);
        Assert.Null(body.CompletedAt);

        var progress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));
        Assert.Empty(progress.CompletedLessonIds);
    }

    [Fact]
    public async Task Complete_lesson_without_enrollment_returns_403()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));

        using var client = ClientFor(userId);
        var response = await client.PostAsync($"/api/lessons/{lesson}/complete", content: null);

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(Factory.Events.LessonCompleted);
    }

    [Fact]
    public async Task Complete_unknown_lesson_returns_404()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (Guid.NewGuid(), 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await client.PostAsync($"/api/lessons/{lesson}/complete", content: null);

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_progress_for_unenrolled_course_returns_403()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        SeedCourse(courseId, (Guid.NewGuid(), 100, 1, 1));

        using var client = ClientFor(userId);
        var response = await client.GetAsync($"/api/courses/{courseId}/progress");

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_continue_for_unenrolled_course_returns_403()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        SeedCourse(courseId, (Guid.NewGuid(), 100, 1, 1));

        using var client = ClientFor(userId);
        var response = await client.GetAsync($"/api/courses/{courseId}/continue");

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_progress_for_course_without_lessons_returns_404()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        SeedCourse(courseId);
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await client.GetAsync($"/api/courses/{courseId}/progress");

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_position_auto_completes_at_90_percent()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();
        var secondLesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1), (secondLesson, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await PutPositionAsync(client, lesson, 90);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

        var progress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));
        Assert.Equal(50m, progress.ProgressPercent);
        Assert.Equal(new[] { lesson }, progress.CompletedLessonIds);
        Assert.Single(Factory.Events.LessonCompleted);
        Assert.Equal(50m, Factory.Events.LessonCompleted[0].CourseProgressPercent);
    }

    [Fact]
    public async Task Update_position_below_threshold_does_not_complete()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await PutPositionAsync(client, lesson, 89.999);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

        var progress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));
        Assert.Equal(0m, progress.ProgressPercent);
        Assert.Empty(progress.CompletedLessonIds);
        Assert.Empty(Factory.Events.LessonCompleted);
    }

    [Fact]
    public async Task Update_position_above_duration_clamps_to_duration()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await PutPositionAsync(client, lesson, 500);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

        var continueResponse = await ReadAsync<ContinueCourseResponse>(
            await client.GetAsync($"/api/courses/{courseId}/continue"));
        Assert.Equal(lesson, continueResponse.LessonId);
        Assert.Equal(100d, continueResponse.PositionSeconds);
    }

    [Fact]
    public async Task Get_continue_returns_first_lesson_when_no_progress()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        SeedCourse(courseId, (first, 100, 1, 1), (second, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        var response = await ReadAsync<ContinueCourseResponse>(
            await client.GetAsync($"/api/courses/{courseId}/continue"));

        Assert.Equal(first, response.LessonId);
        Assert.Equal(0d, response.PositionSeconds);
    }

    [Fact]
    public async Task Get_continue_returns_last_watched_lesson()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        SeedCourse(courseId, (first, 100, 1, 1), (second, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        await PutPositionAsync(client, first, 10);
        Factory.Clock.UtcNow = Factory.Clock.UtcNow.AddSeconds(1);
        await PutPositionAsync(client, second, 20);

        var response = await ReadAsync<ContinueCourseResponse>(
            await client.GetAsync($"/api/courses/{courseId}/continue"));
        Assert.Equal(second, response.LessonId);
        Assert.Equal(20d, response.PositionSeconds);
    }

    [Fact]
    public async Task Get_progress_includes_quiz_results_from_quiz_submitted_event()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var quizId = Guid.NewGuid();

        SeedCourse(courseId, (first, 100, 1, 1), (second, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        await client.PostAsync($"/api/lessons/{first}/complete", content: null);
        await Factory.PublishQuizSubmittedAsync(userId, courseId, second, quizId, 8, 10);

        var progress = await ReadAsync<CourseProgressResponse>(
            await client.GetAsync($"/api/courses/{courseId}/progress"));

        Assert.Equal(50m, progress.ProgressPercent);
        Assert.Equal([first], progress.CompletedLessonIds);
        var quiz = Assert.Single(progress.QuizResults);
        Assert.Equal(quizId, quiz.QuizId);
        Assert.Equal(second, quiz.LessonId);
        Assert.Equal(8, quiz.Score);
        Assert.Equal(10, quiz.MaxScore);
        Assert.True(progress.LastActivityAt >= Factory.Clock.UtcNow);
    }

    [Fact]
    public async Task Quiz_submission_updates_existing_result_instead_of_adding_a_row()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lesson = Guid.NewGuid();
        var quizId = Guid.NewGuid();

        SeedCourse(courseId, (lesson, 100, 1, 1));
        SeedEnrollment(userId, courseId);

        await Factory.PublishQuizSubmittedAsync(userId, courseId, lesson, quizId, 8, 10);
        await Factory.PublishQuizSubmittedAsync(userId, courseId, lesson, quizId, 9, 10);

        using var scope = Factory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProgressRepository>();
        var results = await repository.GetQuizResultsAsync(userId, courseId);
        var result = Assert.Single(results);
        Assert.Equal(9, result.Score);
        Assert.Equal(10, result.MaxScore);
    }

    [Fact]
    public async Task Course_completed_is_published_once_at_100_percent()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        SeedCourse(courseId, (first, 100, 1, 1), (second, 100, 1, 2));
        SeedEnrollment(userId, courseId);

        using var client = ClientFor(userId);
        await client.PostAsync($"/api/lessons/{first}/complete", content: null);
        await client.PostAsync($"/api/lessons/{second}/complete", content: null);

        Assert.Single(Factory.Events.CourseCompleted);
        Assert.Equal(100m, Factory.Events.CourseCompleted[0].ProgressPercent);

        await client.PostAsync($"/api/lessons/{second}/complete", content: null);
        Assert.Single(Factory.Events.CourseCompleted);
    }

    [Fact]
    public async Task Batch_progress_returns_entries_for_multiple_courses()
    {
        var userId = Guid.NewGuid();
        var courseOne = Guid.NewGuid();
        var courseTwo = Guid.NewGuid();
        var firstLesson = Guid.NewGuid();
        var secondLesson = Guid.NewGuid();

        SeedCourse(courseOne, (firstLesson, 100, 1, 1));
        SeedCourse(courseTwo, (secondLesson, 100, 1, 1));
        SeedEnrollment(userId, courseOne);
        SeedEnrollment(userId, courseTwo);

        using var client = ClientFor(userId);
        await client.PostAsync($"/api/lessons/{firstLesson}/complete", content: null);

        using var scope = Factory.CreateScope();
        var progress = scope.ServiceProvider.GetRequiredService<IProgressApi>();
        var result = await progress.GetProgressBatchAsync(userId, [courseOne, courseTwo]);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);
        Assert.Equal(100m, result.Value[courseOne].Percent);
        Assert.Equal(0m, result.Value[courseTwo].Percent);
        Assert.Equal(firstLesson, result.Value[courseOne].LastLessonId);
    }

    [Fact]
    public async Task Batch_progress_with_no_courses_returns_empty_dictionary()
    {
        var userId = Guid.NewGuid();

        using var scope = Factory.CreateScope();
        var progress = scope.ServiceProvider.GetRequiredService<IProgressApi>();
        var result = await progress.GetProgressBatchAsync(userId, []);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }
}