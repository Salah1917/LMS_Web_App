using Lms.Modules.Users.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Users;

/// <summary>
/// Public facade for the Users module. Other modules and <c>Lms.Api</c> depend
/// on this contract only; internal domain/application/infrastructure types stay
/// private.
/// </summary>
public interface IUsersApi
{
    // Own-module endpoints (self/profile, public instructor, admin management).
    Task<Result<UserProfileResponse>> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<UserProfileResponse>> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PublicInstructorResponse>> GetInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default);

    Task<Result<PagedResult<AdminUserResponse>>> GetAdminUsersAsync(
        string? role,
        string? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<AdminUserResponse>> UpdateUserStatusAsync(
        Guid userId,
        UpdateUserStatusRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default);

    // Clean cross-module reads. Other modules use these instead of touching
    // the users schema or Auth data.
    Task<Result<UserProfileResponse>> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<PublicInstructorResponse>> GetPublicInstructorAsync(Guid userId, CancellationToken cancellationToken = default);
}