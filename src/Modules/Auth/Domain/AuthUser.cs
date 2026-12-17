using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Auth.Domain;

/// <summary>
/// Credentials and lifecycle state for one LMS account. Roles are stored
/// separately so admin approval can add the instructor role without rewriting
/// the account or losing the student role.
/// </summary>
public sealed class AuthUser : Entity<Guid>
{
    private AuthUser()
    {
    }

    private AuthUser(
        Guid id,
        string email,
        string fullName,
        string passwordHash,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
        : base(id)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        Status = UserStatus.Pending;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public UserStatus Status { get; private set; }

    public int FailedLoginAttempts { get; private set; }

    public DateTimeOffset? LockoutUntil { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? LastLoginAt { get; private set; }

    public List<AuthUserRole> Roles { get; } = [];

    public static AuthUser Register(
        string email,
        string fullName,
        string passwordHash,
        DateTimeOffset now,
        IEnumerable<string> roles)
    {
        Guard.ThrowIfNullOrWhiteSpace(email, nameof(email));
        Guard.ThrowIfNullOrWhiteSpace(fullName, nameof(fullName));
        Guard.ThrowIfNullOrWhiteSpace(passwordHash, nameof(passwordHash));

        var user = new AuthUser(
            Guid.NewGuid(),
            email.Trim().ToLowerInvariant(),
            fullName.Trim(),
            passwordHash,
            now,
            now);

        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            user.AddRole(role);
        }

        return user;
    }

    public void AddRole(string role)
    {
        Guard.ThrowIfNullOrWhiteSpace(role, nameof(role));

        if (UserRoles.IsValid(role) && !Roles.Any(existing => existing.Role == role))
        {
            Roles.Add(AuthUserRole.Create(Id, role));
        }
    }

    public bool HasRole(string role) => Roles.Any(existing => existing.Role == role);

    public IReadOnlyCollection<string> GetRoleNames() =>
        Roles.Select(existing => existing.Role).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public bool IsLockedOut(DateTimeOffset now) => LockoutUntil > now;

    public void RecordSuccessfulLogin(DateTimeOffset now)
    {
        FailedLoginAttempts = 0;
        LockoutUntil = null;
        LastLoginAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// Records a failed password check. Returns <see langword="true"/> when the
    /// account has been locked for the configured window.
    /// </summary>
    public bool RegisterFailedLogin(DateTimeOffset now, int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedLoginAttempts++;
        UpdatedAt = now;

        if (FailedLoginAttempts < maxAttempts)
        {
            return false;
        }

        LockoutUntil = now.Add(lockoutDuration);
        FailedLoginAttempts = 0;
        return true;
    }

    public void VerifyEmail(DateTimeOffset now)
    {
        Status = UserStatus.Active;
        UpdatedAt = now;
    }

    public void ChangePassword(string passwordHash, DateTimeOffset now)
    {
        Guard.ThrowIfNullOrWhiteSpace(passwordHash, nameof(passwordHash));
        PasswordHash = passwordHash;
        FailedLoginAttempts = 0;
        LockoutUntil = null;
        UpdatedAt = now;
    }

    public void SetStatus(UserStatus status, DateTimeOffset now)
    {
        Status = status;
        UpdatedAt = now;

        if (status == UserStatus.Active)
        {
            FailedLoginAttempts = 0;
            LockoutUntil = null;
        }
    }
}