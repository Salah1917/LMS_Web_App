using Lms.Modules.Users.Data;
using Lms.Modules.Users.Domain;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;

namespace Lms.Modules.Users.Handlers;

public sealed class InstructorApprovedHandler(
    IUsersRepository repository,
    InstructorProfileCache cache,
    IClock clock) : INotificationHandler<InstructorApproved>
{
    public async Task Handle(InstructorApproved notification, CancellationToken cancellationToken)
    {
        var profile = await repository.FindProfileAsync(notification.UserId, includeRoles: true, cancellationToken);
        if (profile is null)
        {
            profile = UserProfile.Register(
                notification.UserId,
                notification.Email,
                notification.FullName,
                [UserRoles.Student, UserRoles.Instructor],
                clock.UtcNow);
            await repository.AddAsync(profile, cancellationToken);
        }
        else
        {
            profile.AddRole(UserRoles.Student);
            profile.AddRole(UserRoles.Instructor);

            if (!string.Equals(profile.FullName, notification.FullName, StringComparison.Ordinal))
            {
                profile.UpdateProfile(
                    fullName: notification.FullName,
                    phone: null,
                    avatarUrl: null,
                    bio: null,
                    headline: null,
                    socialLinks: null,
                    clock.UtcNow);
            }
        }

        if (await repository.FindInstructorProfileAsync(notification.UserId, cancellationToken) is null)
        {
            await repository.AddAsync(InstructorProfile.Create(notification.UserId, clock.UtcNow), cancellationToken);
        }

        await repository.SaveChangesAsync(cancellationToken);
        cache.Remove(notification.UserId);
    }
}