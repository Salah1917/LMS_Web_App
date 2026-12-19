using Lms.Modules.Quizzes.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lms.Modules.Quizzes.Controllers;

[Route("api/instructor/quizzes")]
public sealed class InstructorQuizzesController(IQuizzesApi quizzes) : QuizzesControllerBase
{
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType<QuizResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateQuizRequest request, CancellationToken cancellationToken)
    {
        var result = await quizzes.CreateQuizAsync(GetUserId(), request, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : ProblemFor(result.Error!);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<QuizResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await quizzes.GetQuizForInstructorAsync(GetUserId(), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> Update(Guid id, UpdateQuizRequest request, CancellationToken cancellationToken)
    {
        var result = await quizzes.UpdateQuizAsync(GetUserId(), id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }

    [HttpPost("{id:guid}/questions")]
    [EnableRateLimiting("write")]
    [ProducesResponseType<QuizQuestionDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddQuestion(Guid id, CreateQuestionRequest request, CancellationToken cancellationToken)
    {
        var result = await quizzes.AddQuestionAsync(GetUserId(), id, request, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : ProblemFor(result.Error!);
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> UpdateQuestion(Guid id, Guid questionId, UpdateQuestionRequest request, CancellationToken cancellationToken)
    {
        var result = await quizzes.UpdateQuestionAsync(GetUserId(), id, questionId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }

    [HttpDelete("{id:guid}/questions/{questionId:guid}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> DeleteQuestion(Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var result = await quizzes.DeleteQuestionAsync(GetUserId(), id, questionId, cancellationToken);
        return result.IsSuccess ? NoContent() : ProblemFor(result.Error!);
    }

    [HttpGet("{id:guid}/results")]
    [ProducesResponseType<QuizResultsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Results(Guid id, CancellationToken cancellationToken)
    {
        var result = await quizzes.GetQuizResultsAsync(GetUserId(), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);
    }
}
