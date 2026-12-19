using Lms.Api.Quizzes;
using Lms.Modules.Certificates.Services;
using Lms.Modules.Courses.Data;
using Lms.Modules.Enrollment;
using Lms.Modules.Enrollment.Contracts;
using Lms.Modules.Progress;
using Lms.Modules.Progress.Contracts;
using Lms.Modules.Quizzes;
using Lms.Modules.Quizzes.Contracts;
using Lms.SharedKernel.Common;
using Microsoft.EntityFrameworkCore;

namespace Lms.Quizzes.Tests.Integration;

/// <summary>
/// Exercises the composition-root adapters that wire Quizzes to Enrollment,
/// Courses, Progress and Certificates without any module referencing another.
/// </summary>
public class HostAdapterTests
{
    [Fact]
    public async Task QuizLessonCompletionAdapter_delegates_to_progress_public_api()
    {
        var progress = new RecordingProgressApi();
        var adapter = new QuizLessonCompletionAdapter(progress);
        var userId = Guid.NewGuid();
        var lessonId = Guid.NewGuid();

        await adapter.CompleteLessonAsync(userId, lessonId);
        await adapter.CompleteLessonAsync(userId, lessonId);

        Assert.Equal(2, progress.CompletionCalls.Count);
        Assert.All(progress.CompletionCalls, call =>
        {
            Assert.Equal(userId, call.UserId);
            Assert.Equal(lessonId, call.LessonId);
            Assert.True(call.Completed);
        });
    }

    [Fact]
    public async Task QuizLessonAccessAdapter_forwards_course_access_and_checks_ownership_via_courses()
    {
        var enrollment = new StubEnrollmentApi { CanAccessResult = true };
        var options = new DbContextOptionsBuilder<CoursesDbContext>()
            .UseInMemoryDatabase($"LmsQuizzesHostAdapterTests_{Guid.NewGuid():N}")
            .Options;
        await using var courses = new CoursesDbContext(options);
        var adapter = new QuizLessonAccessAdapter(enrollment, courses);
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        Assert.True(await adapter.CanAccessCourseAsync(userId, courseId));
        Assert.Equal((userId, courseId), enrollment.LastAccessCall);
        Assert.False(await adapter.IsInstructorOwnerAsync(userId, courseId));
    }

    [Fact]
    public async Task CertificateRequiredQuizzesAdapter_forwards_gate_result()
    {
        var quizzes = new StubQuizzesApi { GateResult = Result.Success() };
        var adapter = new CertificateRequiredQuizzesAdapter(quizzes);
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var completedAt = DateTimeOffset.UtcNow;

        var allowed = await adapter.EnsureRequiredQuizzesPassedAsync(userId, courseId, completedAt);
        Assert.True(allowed.IsSuccess);
        Assert.Equal((userId, courseId), quizzes.LastGateCall);

        quizzes.GateResult = Result.Failure(new Error("required_quiz_not_passed", "A required quiz has not been passed.", ErrorType.Forbidden));
        var blocked = await adapter.EnsureRequiredQuizzesPassedAsync(userId, courseId, completedAt);
        Assert.False(blocked.IsSuccess);
        Assert.Equal("required_quiz_not_passed", blocked.Error!.Code);
    }

    private sealed class RecordingProgressApi : IProgressApi
    {
        public List<(Guid UserId, Guid LessonId, bool Completed)> CompletionCalls { get; } = [];

        public Task<Result<LessonCompletionResponse>> CompleteLessonAsync(
            Guid userId, Guid lessonId, bool completed, CancellationToken cancellationToken = default)
        {
            CompletionCalls.Add((userId, lessonId, completed));
            return Task.FromResult(Result<LessonCompletionResponse>.Success(
                new LessonCompletionResponse(lessonId, Guid.Empty, completed, 100m, DateTimeOffset.UtcNow)));
        }

        public Task<Result<UpdatePositionResponse>> UpdatePositionAsync(
            Guid userId, Guid lessonId, double positionSeconds, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<Result<CourseProgressResponse>> GetCourseProgressAsync(
            Guid userId, Guid courseId, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<Result<ContinueCourseResponse>> GetContinueCourseAsync(
            Guid userId, Guid courseId, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<Result<IReadOnlyDictionary<Guid, CourseProgressBatchEntry>>> GetProgressBatchAsync(
            Guid userId, IReadOnlyList<Guid> courseIds, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();
    }

    private sealed class StubEnrollmentApi : IEnrollmentApi
    {
        public bool CanAccessResult { get; set; }
        public (Guid UserId, Guid CourseId)? LastAccessCall { get; private set; }

        public Task<bool> CanAccess(Guid userId, Guid courseId, CancellationToken cancellationToken = default)
        {
            LastAccessCall = (userId, courseId);
            return Task.FromResult(CanAccessResult);
        }

        public Task InvalidateAccess(Guid userId, Guid courseId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<Result<EnrollCourseResponse>> EnrollInCourseAsync(Guid courseId, Guid userId, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<Result<PagedResult<MyEnrollmentResponse>>> GetMyEnrollmentsAsync(Guid userId, string? status, int page, int pageSize, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<Result<RefundRequestResponse>> RequestRefundAsync(Guid enrollmentId, Guid userId, string? reason, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();
    }

    private sealed class StubQuizzesApi : IQuizzesApi
    {
        public Result GateResult { get; set; } = Result.Success();
        public (Guid UserId, Guid CourseId)? LastGateCall { get; private set; }

        public Task<Result> EnsureRequiredQuizzesPassedAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default)
        {
            LastGateCall = (studentId, courseId);
            return Task.FromResult(GateResult);
        }

        public Task<Result<QuizResponse>> CreateQuizAsync(Guid instructorId, CreateQuizRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<QuizResponse>> GetQuizForInstructorAsync(Guid instructorId, Guid quizId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<QuizResponse>> UpdateQuizAsync(Guid instructorId, Guid quizId, UpdateQuizRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<QuizQuestionDto>> AddQuestionAsync(Guid instructorId, Guid quizId, CreateQuestionRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<QuizQuestionDto>> UpdateQuestionAsync(Guid instructorId, Guid quizId, Guid questionId, UpdateQuestionRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result> DeleteQuestionAsync(Guid instructorId, Guid quizId, Guid questionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<QuizResultsResponse>> GetQuizResultsAsync(Guid instructorId, Guid quizId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<StartAttemptResponse>> StartAttemptAsync(Guid studentId, Guid quizId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<AttemptResultResponse>> SubmitAttemptAsync(Guid studentId, Guid attemptId, SubmitAttemptRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Result<IReadOnlyList<AttemptSummaryResponse>>> GetMyAttemptsAsync(Guid studentId, Guid quizId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
