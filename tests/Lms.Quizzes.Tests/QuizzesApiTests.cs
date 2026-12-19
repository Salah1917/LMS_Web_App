using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Quizzes.Contracts;

namespace Lms.Quizzes.Tests;

public class QuizzesApiTests(QuizzesApiFactory factory) : IClassFixture<QuizzesApiFactory>
{
    [Fact]
    public async Task Start_then_submit_grades_and_publishes_without_leaking_answers()
    {
        var instructor = Guid.NewGuid();
        var student = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var lessonId = Guid.NewGuid();
        factory.Access.AllowOwner(instructor, courseId);
        factory.Access.AllowStudent(student, courseId);

        var instructorClient = factory.ClientFor(instructor);
        var created = await instructorClient.PostAsJsonAsync("/api/instructor/quizzes", new CreateQuizRequest(courseId, lessonId, "Quiz", new QuizSettingsDto(60, 10, 2, false, false, ShowAnswersAfter.after_pass)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var quiz = await created.Content.ReadFromJsonAsync<QuizResponse>();
        Assert.NotNull(quiz);

        var q = await instructorClient.PostAsJsonAsync($"/api/instructor/quizzes/{quiz.Id}/questions",
            new CreateQuestionRequest(QuizQuestionType.single_choice, "Q1", 1, 0,
                [new CreateOptionRequest("A", true), new CreateOptionRequest("B", false)]));
        Assert.Equal(HttpStatusCode.Created, q.StatusCode);
        var question = await q.Content.ReadFromJsonAsync<QuizQuestionDto>();
        Assert.NotNull(question);

        var studentClient = factory.ClientFor(student);
        var start = await studentClient.PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var attempt = await start.Content.ReadFromJsonAsync<StartAttemptResponse>();
        Assert.NotNull(attempt);
        Assert.False(attempt.Resumed);
        var option = Assert.Single(attempt.Questions).Options.First(o => o.Text == "A");

        var resume = await studentClient.PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        var resumed = await resume.Content.ReadFromJsonAsync<StartAttemptResponse>();
        Assert.NotNull(resumed);
        Assert.True(resumed.Resumed);
        Assert.Equal(attempt.AttemptId, resumed.AttemptId);

        var submit = await studentClient.PostAsJsonAsync($"/api/quiz-attempts/{attempt.AttemptId}/submit",
            new SubmitAttemptRequest([new AttemptAnswerRequest(question.Id, [option.Id])]));
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        var result = await submit.Content.ReadFromJsonAsync<AttemptResultResponse>();
        Assert.NotNull(result);
        Assert.Equal(1, result.Score);
        Assert.True(result.Passed);
        Assert.NotNull(result.Answers); // after_pass + passed

        Assert.Contains(factory.Events.Submissions, e => e.UserId == student && e.QuizId == quiz.Id);
        Assert.Contains((student, lessonId), factory.Completion.Calls);

        var secondSubmit = await studentClient.PostAsJsonAsync($"/api/quiz-attempts/{attempt.AttemptId}/submit",
            new SubmitAttemptRequest([]));
        Assert.Equal(HttpStatusCode.Conflict, secondSubmit.StatusCode);
    }

    [Fact]
    public async Task Unauthorized_student_is_forbidden_and_non_owner_is_forbidden_for_results()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.Access.AllowOwner(owner, courseId);
        var client = factory.ClientFor(owner);
        var created = await client.PostAsJsonAsync("/api/instructor/quizzes", new CreateQuizRequest(courseId, null, "Q", new QuizSettingsDto(60, null, 3, false, false, ShowAnswersAfter.never)));
        var quiz = await created.Content.ReadFromJsonAsync<QuizResponse>();
        Assert.NotNull(quiz);

        var results = await factory.ClientFor(other).GetAsync($"/api/instructor/quizzes/{quiz.Id}/results");
        Assert.Equal(HttpStatusCode.Forbidden, results.StatusCode);

        var start = await factory.ClientFor(other).PostAsync($"/api/quizzes/{quiz.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.Forbidden, start.StatusCode);
    }
}
