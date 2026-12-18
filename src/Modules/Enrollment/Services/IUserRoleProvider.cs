namespace Lms.Modules.Enrollment.Services;

/// <summary>Clean seam for role checks owned by Auth; admins bypass course access.</summary>
public interface IUserRoleProvider
{
    Task<bool> IsAdminAsync(Guid userId, CancellationToken cancellationToken = default);
}
