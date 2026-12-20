using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Monetary amount in a specific currency. Immutable value object.
/// Stored as integer minor units (cents) to avoid floating-point issues.
/// </summary>
public sealed class Money : ValueObject
{
    public const int MaxMajorUnits = 10_000_000; // 10 million
    public const string DefaultCurrency = "USD";

    private Money(long amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>Amount in minor units (e.g., cents for USD).</summary>
    public long Amount { get; }

    /// <summary>ISO 4217 currency code (e.g., USD, EUR).</summary>
    public string Currency { get; }

    public static Result<Money> FromMajorUnits(decimal majorUnits, string currency = DefaultCurrency)
    {
        if (majorUnits < 0)
        {
            return Result<Money>.Failure("money_negative", "Amount cannot be negative.");
        }

        if (majorUnits > MaxMajorUnits)
        {
            return Result<Money>.Failure("money_too_large", $"Amount cannot exceed {MaxMajorUnits:N0} {currency}.");
        }

        var minorUnits = (long)Math.Round(majorUnits * 100, MidpointRounding.AwayFromZero);
        return Result<Money>.Success(new Money(minorUnits, currency.ToUpperInvariant()));
    }

    public static Result<Money> FromMinorUnits(long minorUnits, string currency = DefaultCurrency)
    {
        if (minorUnits < 0)
        {
            return Result<Money>.Failure("money_negative", "Amount cannot be negative.");
        }

        var maxMinor = MaxMajorUnits * 100L;
        if (minorUnits > maxMinor)
        {
            return Result<Money>.Failure("money_too_large", $"Amount cannot exceed {MaxMajorUnits:N0} {currency}.");
        }

        return Result<Money>.Success(new Money(minorUnits, currency.ToUpperInvariant()));
    }

    public decimal ToMajorUnits() => Amount / 100m;

    public static Money Zero(string currency = DefaultCurrency) => new(0, currency);

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
        {
            throw new InvalidOperationException($"Cannot add {Currency} and {other.Currency}.");
        }
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        if (Currency != other.Currency)
        {
            throw new InvalidOperationException($"Cannot subtract {Currency} and {other.Currency}.");
        }
        return new Money(Amount - other.Amount, Currency);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{ToMajorUnits():N2} {Currency}";
}