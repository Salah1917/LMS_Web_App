using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published when an admin approves an instructor application. Roles are
/// additive: the account keeps its existing roles and gains <c>instructor</c>.
/// </summary>
public sealed record InstructorApproved(
    Guid ApplicationId,
    Guid UserId,
    string Email,
    string FullName,
    DateTimeOffset OccurredAt) : INotification;