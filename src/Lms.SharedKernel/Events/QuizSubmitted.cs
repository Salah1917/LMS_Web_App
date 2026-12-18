using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Quizzes when a submission is finalized. Progress stores the result
/// for course progress/quiz history without referencing the Quizzes module.
/// </summary>
public sealed record QuizSubmitted(
    Guid SubmissionId,
    Guid UserId,
    Guid CourseId,
    Guid? LessonId,
    Guid? QuizId,
    int Score,
    int MaxScore,
    DateTimeOffset CompletedAt) : INotification;