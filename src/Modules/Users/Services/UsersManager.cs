using Lms.Modules.Users.Contracts;
using Lms.Modules.Users.Data;
using Lms.Modules.Users.Domain;
using Lms.SharedKernel.Accounts;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Users.Services;

public sealed class UsersManager : IUsersApi
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private readonly IUsersRepository _repository;
    private readonly InstructorProfileCache _cache;
    private readonly IUserAccountManager _accounts;
    private readonly IClock _clock;
    private readonly ILogger<UsersManager> _logger;

    public UsersManager(
        IUsersRepository repository,
        InstructorProfileCache cache,
        IUserAccountManager accounts,
        IClock clock,
        ILogger<UsersManager> logger)
    {
        _repository = repository;
        _cache = cache;
        _accounts = accounts;
        _clock = clock;
        _logger = logger;
    }

    public Task<Result<UserProfileResponse>> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default) =>
        GetUserProfileAsync(userId, cancellationToken);

    public async Task<Result<UserProfileResponse>> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Email is not null)
        {
            return Fail<UserProfileResponse>("email_not_updateable", "Email cannot be changed through this endpoint.", ErrorType.Validation);
        }

        if (request.Bio is { Length: > UserProfile.MaxBioLength })
        {
            return Fail<UserProfileResponse>("bio_too_long", $"Bio cannot exceed {UserProfile.MaxBioLength} characters.", ErrorType.Validation);
        }

        var profile = await _repository.FindProfileAsync(userId, includeRoles: true, cancellationToken);
        if (profile is null)
        {
            return Fail<UserProfileResponse>("profile_not_found", "Profile not found.", ErrorType.NotFound);
        }

        try
        {
            profile.UpdateProfile(
                request.FullName,
                request.Phone,
                request.AvatarUrl,
                request.Bio,
                request.Headline,
                request.SocialLinks,
                _clock.UtcNow);
        }
        catch (DomainException ex)
        {
            return Fail<UserProfileResponse>("validation_failed", ex.Message, ErrorType.Validation);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        if (profile.HasRole(UserRoles.Instructor))
        {
            _cache.Remove(userId);
        }

        _logger.LogInformation("Profile updated for user {UserId}", userId);
        return Result<UserProfileResponse>.Success(MapProfile(profile));
    }

    public async Task<Result<PublicInstructorResponse>> GetInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGet(instructorId, out var cached))
        {
            _logger.LogDebug("Instructor profile cache hit for {InstructorId}", instructorId);
            return Result<PublicInstructorResponse>.Success(cached);
        }

        _logger.LogDebug("Instructor profile cache miss for {InstructorId}", instructorId);

        var profile = await _repository.FindProfileAsync(instructorId, includeRoles: true, cancellationToken);
        if (profile is null ||
            !profile.HasRole(UserRoles.Instructor) ||
            profile.Status != AccountStatus.Active)
        {
            return Fail<PublicInstructorResponse>("instructor_not_found", "Instructor not found.", ErrorType.NotFound);
        }

        var stats = await _repository.FindInstructorProfileAsync(instructorId, cancellationToken);
        var response = new PublicInstructorResponse(
            profile.Id,
            profile.FullName,
            profile.Headline,
            profile.Bio,
            profile.AvatarUrl,
            stats?.CourseCount ?? 0,
            stats?.StudentCount ?? 0,
            stats?.AverageRating ?? 0m,
            Array.Empty<PublicCourseSummary>());

        _cache.Set(instructorId, response);
        return Result<PublicInstructorResponse>.Success(response);
    }

    public Task<Result<PagedResult<AdminUserResponse>>> GetAdminUsersAsync(
        string? role,
        string? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (role is not null && !UserRoles.IsValid(role))
        {
            return Task.FromResult(Fail<PagedResult<AdminUserResponse>>(
                "invalid_role",
                $"Role must be one of: {string.Join(", ", UserRoles.All)}.",
                ErrorType.Validation));
        }

        AccountStatus? parsedStatus = null;
        if (status is not null)
        {
            if (!Enum.TryParse<AccountStatus>(status, ignoreCase: true, out var statusValue))
            {
                return Task.FromResult(Fail<PagedResult<AdminUserResponse>>(
                    "invalid_status",
                    $"Status must be one of: {string.Join(", ", Enum.GetNames<AccountStatus>())}.",
                    ErrorType.Validation));
            }
            parsedStatus = statusValue;
        }

        page = page < 1 ? 1 : page;
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        return QueryUsersAsync(role, parsedStatus, search, page, pageSize, cancellationToken);
    }

    private async Task<Result<PagedResult<AdminUserResponse>>> QueryUsersAsync(
        string? role,
        AccountStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var (profiles, total) = await _repository.QueryUsersAsync(role, status, search, page, pageSize, cancellationToken);
        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        return Result<PagedResult<AdminUserResponse>>.Success(new PagedResult<AdminUserResponse>(
            profiles.Select(MapAdmin).ToArray(),
            page,
            pageSize,
            total,
            totalPages));
    }

    public async Task<Result<AdminUserResponse>> UpdateUserStatusAsync(
        Guid userId,
        UpdateUserStatusRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AccountStatus>(request.Status, ignoreCase: true, out var newStatus))
        {
            return Fail<AdminUserResponse>("invalid_status", $"Status must be one of: {string.Join(", ", Enum.GetNames<AccountStatus>())}.", ErrorType.Validation);
        }

        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        if (reason is { Length: > UserAuditLogEntry.MaxReasonLength })
        {
            return Fail<AdminUserResponse>("reason_too_long", $"Reason cannot exceed {UserAuditLogEntry.MaxReasonLength} characters.", ErrorType.Validation);
        }

        var profile = await _repository.FindProfileAsync(userId, includeRoles: true, cancellationToken);
        if (profile is null)
        {
            return Fail<AdminUserResponse>("user_not_found", "User not found.", ErrorType.NotFound);
        }

        if (profile.Status == newStatus)
        {
            return Result<AdminUserResponse>.Success(MapAdmin(profile));
        }

        var account = await _accounts.SetStatusAsync(userId, newStatus, reason, cancellationToken);
        if (!account.IsSuccess)
        {
            return Fail<AdminUserResponse>(account.Error!.Code, account.Error.Description, account.Error.Type);
        }

        var previous = profile.Status;
        profile.ChangeStatus(newStatus, _clock.UtcNow);

        var audit = UserAuditLogEntry.Record(adminUserId, userId, previous, newStatus, reason, _clock.UtcNow);
        await _repository.AddAsync(audit, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        if (profile.HasRole(UserRoles.Instructor))
        {
            _cache.Remove(userId);
        }

        return Result<AdminUserResponse>.Success(MapAdmin(profile));
    }

    public Task<Result<UserProfileResponse>> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return LoadProfileAsync(userId, cancellationToken);
    }

    public Task<Result<PublicInstructorResponse>> GetPublicInstructorAsync(Guid userId, CancellationToken cancellationToken = default) =>
        GetInstructorAsync(userId, cancellationToken);

    private async Task<Result<UserProfileResponse>> LoadProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await _repository.FindProfileAsync(userId, includeRoles: true, cancellationToken);
        return profile is null
            ? Fail<UserProfileResponse>("profile_not_found", "Profile not found.", ErrorType.NotFound)
            : Result<UserProfileResponse>.Success(MapProfile(profile));
    }

    private static UserProfileResponse MapProfile(UserProfile profile) => new(
        profile.Id,
        profile.Email,
        profile.FullName,
        profile.GetRoleNames().ToList(),
        profile.AvatarUrl,
        profile.Bio,
        profile.Headline,
        profile.SocialLinks,
        profile.Phone,
        profile.CreatedAt);

    private static AdminUserResponse MapAdmin(UserProfile profile) => new(
        profile.Id,
        profile.Email,
        profile.FullName,
        profile.GetRoleNames().ToList(),
        profile.Status.ToString(),
        profile.CreatedAt,
        profile.UpdatedAt);

    private static Result<T> Fail<T>(string code, string description, ErrorType type) => Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(string code, string description, ErrorType type) => Result.Failure(new Error(code, description, type));
}