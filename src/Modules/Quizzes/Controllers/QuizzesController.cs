using Lms.Modules.Quizzes.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lms.Modules.Quizzes.Controllers;

[Route("api/quizzes")]
public sealed class QuizzesController(IQuizzesApi quizzes) : QuizzesControllerBase
{
    [HttpPost("{id:guid}/attempts")]
    [EnableRateLimiting("write")]
    [ProducesResponseType<StartAttemptResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> StartAttempt(Guid id, CancellationToken cancellationToken)
    {
        var result = await quizzes.StartAttemptAsync(GetUserId(), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }

    [HttpGet("{id:guid}/attempts/me")]
    [ProducesResponseType<IReadOnlyList<AttemptSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MyAttempts(Guid id, CancellationToken cancellationToken)
    {
        var result = await quizzes.GetMyAttemptsAsync(GetUserId(), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }
}

[Route("api/quiz-attempts")]
public sealed class QuizAttemptsController(IQuizzesApi quizzes) : QuizzesControllerBase
{
    [HttpPost("{id:guid}/submit")]
    [EnableRateLimiting("write")]
    [ProducesResponseType<AttemptResultResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(Guid id, SubmitAttemptRequest request, CancellationToken cancellationToken)
    {
        var result = await quizzes.SubmitAttemptAsync(GetUserId(), id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }
}
