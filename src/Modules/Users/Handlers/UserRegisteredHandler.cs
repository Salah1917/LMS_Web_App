using Lms.Modules.Users.Data;
using Lms.Modules.Users.Domain;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;

namespace Lms.Modules.Users.Handlers;

public sealed class UserRegisteredHandler(IUsersRepository repository, IClock clock) : INotificationHandler<UserRegistered>
{
    public async Task Handle(UserRegistered notification, CancellationToken cancellationToken)
    {
        var existing = await repository.FindProfileAsync(notification.UserId, includeRoles: false, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        IReadOnlyList<string> roles = notification.RequestedRole.Equals(UserRoles.Instructor, StringComparison.OrdinalIgnoreCase)
            ? [UserRoles.Student]
            : UserRoles.IsValid(notification.RequestedRole)
                ? [notification.RequestedRole]
                : [UserRoles.Student];

        var profile = UserProfile.Register(
            notification.UserId,
            notification.Email,
            notification.FullName,
            roles,
            clock.UtcNow);

        await repository.AddAsync(profile, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
    }
}