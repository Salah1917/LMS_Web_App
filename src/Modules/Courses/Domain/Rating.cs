using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Course rating (1-5 stars). Immutable value object.
/// </summary>
public sealed class Rating : ValueObject
{
    public const int MinValue = 1;
    public const int MaxValue = 5;

    private Rating(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Result<Rating> Create(int value)
    {
        if (value < MinValue || value > MaxValue)
        {
            return Result<Rating>.Failure("rating_invalid", $"Rating must be between {MinValue} and {MaxValue}.");
        }
        return Result<Rating>.Success(new Rating(value));
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();

    public static implicit operator int(Rating rating) => rating.Value;
}