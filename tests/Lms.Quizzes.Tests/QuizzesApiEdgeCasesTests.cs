using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Quizzes.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Quizzes.Tests;

public class QuizzesApiEdgeCasesTests(QuizzesApiFactory factory) : IClassFixture<QuizzesApiFactory>
{
    [Fact]
    public async Task Starting_at_max_attempts_returns_403_with_attempt_metadata()
    {
        var (owner, student, courseId, quiz) = await CreateQuizAsync(1, ShowAnswersAfter.always, 10);
        var client = factory.ClientFor(student);

        var first = await client.PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var attempt = await first.Content.ReadFromJsonAsync<StartAttemptResponse>();
        Assert.NotNull(attempt);
        await client.PostAsJsonAsync($"/api/quiz-attempts/{attempt.AttemptId}/submit", new SubmitAttemptRequest([]));

        var second = await client.PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.Forbidden, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("max_attempts_reached", GetCode(problem));
        Assert.Equal(1, GetNumber(problem, "attempts_used"));
        Assert.Equal(1, GetNumber(problem, "max_attempts"));
    }

    [Fact]
    public async Task Submitting_another_users_attempt_returns_403()
    {
        var (_, student, courseId, quiz) = await CreateQuizAsync(3, ShowAnswersAfter.always, 10);
        var start = await factory.ClientFor(student).PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        var attempt = await start.Content.ReadFromJsonAsync<StartAttemptResponse>();
        Assert.NotNull(attempt);

        var other = Guid.NewGuid();
        var response = await factory.ClientFor(other).PostAsJsonAsync(
            $"/api/quiz-attempts/{attempt.AttemptId}/submit", new SubmitAttemptRequest([]));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Show_answers_after_never_does_not_expose_correct_answers()
    {
        var (_, student, _, quiz) = await CreateQuizAsync(3, ShowAnswersAfter.never, 10);
        var client = factory.ClientFor(student);
        var start = await client.PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        var attempt = await start.Content.ReadFromJsonAsync<StartAttemptResponse>();
        Assert.NotNull(attempt);

        var submit = await client.PostAsJsonAsync($"/api/quiz-attempts/{attempt.AttemptId}/submit", new SubmitAttemptRequest([]));

        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        var result = await submit.Content.ReadFromJsonAsync<AttemptResultResponse>();
        Assert.NotNull(result);
        Assert.Null(result.Answers);
    }

    [Fact]
    public async Task Submitting_after_grace_period_sets_timed_out()
    {
        var (_, student, _, quiz) = await CreateQuizAsync(3, ShowAnswersAfter.always, 1);
        var client = factory.ClientFor(student);
        var start = await client.PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        var attempt = await start.Content.ReadFromJsonAsync<StartAttemptResponse>();
        Assert.NotNull(attempt);
        Assert.NotNull(attempt.ExpiresAt);

        var originalNow = factory.Clock.UtcNow;
        try
        {
            factory.Clock.UtcNow = attempt.ExpiresAt.Value.AddMinutes(1);
            var submit = await client.PostAsJsonAsync($"/api/quiz-attempts/{attempt.AttemptId}/submit", new SubmitAttemptRequest([]));

            Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
            var result = await submit.Content.ReadFromJsonAsync<AttemptResultResponse>();
            Assert.NotNull(result);
            Assert.True(result.TimedOut);
        }
        finally
        {
            factory.Clock.UtcNow = originalNow;
        }
    }

    private async Task<(Guid Owner, Guid Student, Guid CourseId, QuizResponse Quiz)> CreateQuizAsync(
        int maxAttempts, ShowAnswersAfter showAnswersAfter, int? timeLimitMinutes)
    {
        var owner = Guid.NewGuid();
        var student = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.Access.AllowOwner(owner, courseId);
        factory.Access.AllowStudent(student, courseId);

        var created = await factory.ClientFor(owner).PostAsJsonAsync("/api/instructor/quizzes",
            new CreateQuizRequest(courseId, Guid.NewGuid(), "Quiz",
                new QuizSettingsDto(60, timeLimitMinutes, maxAttempts, false, false, showAnswersAfter)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var quiz = await created.Content.ReadFromJsonAsync<QuizResponse>();
        Assert.NotNull(quiz);

        var question = await factory.ClientFor(owner).PostAsJsonAsync($"/api/instructor/quizzes/{quiz.Id}/questions",
            new CreateQuestionRequest(QuizQuestionType.single_choice, "Q1", 1, 0,
                [new CreateOptionRequest("A", true), new CreateOptionRequest("B", false)]));
        Assert.Equal(HttpStatusCode.Created, question.StatusCode);
        return (owner, student, courseId, quiz);
    }

    private static string? GetCode(ProblemDetails problem) =>
        problem.Extensions.TryGetValue("code", out var value) ? value?.ToString() : null;

    private static int GetNumber(ProblemDetails problem, string key) =>
        problem.Extensions.TryGetValue(key, out var value) && value is not null
            ? Convert.ToInt32(value is System.Text.Json.JsonElement element ? element.GetInt32() : value)
            : -1;
}
