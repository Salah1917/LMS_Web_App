using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published when a new account is created in Auth. Consumers provision their
/// own read models (for example the Users profile) without accessing Auth data.
/// </summary>
public sealed record UserRegistered(
    Guid UserId,
    string Email,
    string FullName,
    string RequestedRole,
    DateTimeOffset OccurredAt) : INotification;