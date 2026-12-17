using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using System.Text.RegularExpressions;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// URL-friendly identifier for courses. Immutable value object.
/// </summary>
public sealed class Slug : ValueObject
{
    public const int MaxLength = 200;

    private Slug(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Slug> Create(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result<Slug>.Failure("slug_empty", "Slug cannot be empty.");
        }

        var normalized = input.Trim().ToLowerInvariant();
        normalized = Regex.Replace(normalized, @"[^a-z0-9\-]", "");
        normalized = Regex.Replace(normalized, @"-+", "-").Trim('-');

        if (normalized.Length == 0)
        {
            return Result<Slug>.Failure("slug_invalid", "Slug must contain at least one alphanumeric character.");
        }

        if (normalized.Length > MaxLength)
        {
            return Result<Slug>.Failure("slug_too_long", $"Slug cannot exceed {MaxLength} characters.");
        }

        return Result<Slug>.Success(new Slug(normalized));
    }

    public static Slug CreateUnsafe(string normalizedValue) => new(normalizedValue);

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(Slug slug) => slug.Value;
}