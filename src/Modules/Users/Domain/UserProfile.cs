using Lms.SharedKernel.Accounts;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Users.Domain;

/// <summary>
/// Read model/provisioned profile for one Auth account. Email is immutable here
/// (email changes have a dedicated flow), while display and social fields are
/// user-editable through <c>PUT /api/users/me</c>.
/// </summary>
public sealed class UserProfile : Entity<Guid>
{
    public const int MaxEmailLength = 320;
    public const int MaxFullNameLength = 200;
    public const int MaxBioLength = 1000;
    public const int MaxHeadlineLength = 200;
    public const int MaxPhoneLength = 32;
    public const int MaxProfileUrlLength = 2048;
    public const int MaxSocialPlatformLength = 50;

    private readonly List<UserProfileRole> _roles = [];

    private UserProfile()
    {
    }

    private UserProfile(Guid id, string email, string fullName, DateTimeOffset now)
        : base(id)
    {
        Email = email;
        FullName = fullName;
        Status = AccountStatus.Active;
        CreatedAt = now;
        UpdatedAt = now;
        SocialLinks = new(StringComparer.OrdinalIgnoreCase);
    }

    public string Email { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public string? Phone { get; private set; }

    public string? AvatarUrl { get; private set; }

    public string? Bio { get; private set; }

    public string? Headline { get; private set; }

    public Dictionary<string, string> SocialLinks { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    public AccountStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<UserProfileRole> Roles => _roles;

    public static UserProfile Register(
        Guid userId,
        string email,
        string fullName,
        IEnumerable<string> roles,
        DateTimeOffset now)
    {
        Guard.ThrowIfNullOrWhiteSpace(email, nameof(email));
        Guard.ThrowIfNullOrWhiteSpace(fullName, nameof(fullName));

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var trimmedName = fullName.Trim();

        if (normalizedEmail.Length > MaxEmailLength)
        {
            throw new DomainException($"Email cannot exceed {MaxEmailLength} characters.");
        }

        if (!normalizedEmail.Contains('@') || normalizedEmail.Any(char.IsWhiteSpace))
        {
            throw new DomainException("Email is not valid.");
        }

        if (trimmedName.Length > MaxFullNameLength)
        {
            throw new DomainException($"Full name cannot exceed {MaxFullNameLength} characters.");
        }

        var profile = new UserProfile(userId, normalizedEmail, trimmedName, now);

        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            profile.AddRole(role);
        }

        return profile;
    }

    public IReadOnlyCollection<string> GetRoleNames() =>
        _roles.Select(role => role.Role).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public bool HasRole(string role) =>
        _roles.Any(existing => string.Equals(existing.Role, role, StringComparison.OrdinalIgnoreCase));

    public void AddRole(string role)
    {
        Guard.ThrowIfNullOrWhiteSpace(role, nameof(role));

        var trimmed = role.Trim();
        if (!UserRoles.IsValid(trimmed))
        {
            throw new DomainException($"Invalid role '{trimmed}'.");
        }

        if (HasRole(trimmed))
        {
            return;
        }

        _roles.Add(UserProfileRole.Create(Id, trimmed));
    }

    public void UpdateProfile(
        string? fullName,
        string? phone,
        string? avatarUrl,
        string? bio,
        string? headline,
        IReadOnlyDictionary<string, string>? socialLinks,
        DateTimeOffset now)
    {
        if (fullName is not null)
        {
            var trimmed = fullName.Trim();
            if (trimmed.Length == 0)
            {
                throw new DomainException("Full name cannot be empty.");
            }

            if (trimmed.Length > MaxFullNameLength)
            {
                throw new DomainException($"Full name cannot exceed {MaxFullNameLength} characters.");
            }

            FullName = trimmed;
        }

        Phone = NormalizeOptionalText(phone, MaxPhoneLength, "Phone", clearEmpty: true);
        AvatarUrl = NormalizeOptionalUrl(avatarUrl, "Avatar URL");
        Bio = NormalizeOptionalText(bio, MaxBioLength, "Bio", clearEmpty: true);
        Headline = NormalizeOptionalText(headline, MaxHeadlineLength, "Headline", clearEmpty: true);

        if (socialLinks is not null)
        {
            SocialLinks = ValidateSocialLinks(socialLinks);
        }

        UpdatedAt = now;
    }

    public void ChangeStatus(AccountStatus status, DateTimeOffset now)
    {
        Status = status;
        UpdatedAt = now;
    }

    private static string? NormalizeOptionalText(string? value, int maxLength, string fieldName, bool clearEmpty)
    {
        if (value is null)
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            if (clearEmpty)
            {
                return null;
            }

            throw new DomainException($"{fieldName} cannot be empty.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{fieldName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private static string? NormalizeOptionalUrl(string? value, string fieldName)
    {
        if (value is null)
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.Length > MaxProfileUrlLength)
        {
            throw new DomainException($"{fieldName} cannot exceed {MaxProfileUrlLength} characters.");
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException($"{fieldName} must be an absolute http or https URL.");
        }

        return trimmed;
    }

    private static Dictionary<string, string> ValidateSocialLinks(IReadOnlyDictionary<string, string> links)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in links)
        {
            var platform = pair.Key.Trim();
            if (platform.Length == 0 || platform.Length > MaxSocialPlatformLength)
            {
                throw new DomainException($"Social link platforms must be between 1 and {MaxSocialPlatformLength} characters.");
            }

            if (result.ContainsKey(platform))
            {
                throw new DomainException($"Duplicate social link platform '{platform}'.");
            }

            var url = pair.Value.Trim();
            if (url.Length == 0)
            {
                throw new DomainException("Social link URLs cannot be empty.");
            }

            if (url.Length > MaxProfileUrlLength)
            {
                throw new DomainException("Social link URLs cannot exceed 2048 characters.");
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new DomainException("Social link URLs must be absolute http or https URLs.");
            }

            result[platform] = url;
        }

        return result;
    }
}