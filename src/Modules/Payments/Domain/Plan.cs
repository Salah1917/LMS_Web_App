using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Payments.Domain;

/// <summary>
/// A subscription plan (monthly or yearly). Plans are configuration-like
/// entities and are seeded by the host.
/// </summary>
public sealed class Plan : Entity<Guid>
{
    public const int MaxNameLength = 100;
    public const int MaxCurrencyLength = 10;

    // EF Core constructor
    private Plan() : base(Guid.Empty)
    {
        Name = string.Empty;
        Currency = string.Empty;
        Features = [];
    }

    private Plan(
        Guid id,
        string name,
        PlanInterval interval,
        decimal price,
        string currency,
        IReadOnlyList<string> features,
        bool isActive)
        : base(id)
    {
        Name = name;
        Interval = interval;
        Price = price;
        Currency = currency;
        Features = features;
        IsActive = isActive;
    }

    public string Name { get; private set; }
    public PlanInterval Interval { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; }
    public IReadOnlyList<string> Features { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<Plan> Create(
        Guid id,
        string name,
        PlanInterval interval,
        decimal price,
        string currency,
        IReadOnlyList<string>? features = null,
        bool isActive = true)
    {
        if (id == Guid.Empty)
        {
            return Fail<Plan>("plan_id_required", "A plan id is required.", ErrorType.Validation);
        }
        if (string.IsNullOrWhiteSpace(name) || name.Length > MaxNameLength)
        {
            return Fail<Plan>("name_invalid", "A name of 100 characters or fewer is required.", ErrorType.Validation);
        }
        if (price < 0m)
        {
            return Fail<Plan>("price_invalid", "The price must be zero or greater.", ErrorType.Validation);
        }
        if (string.IsNullOrWhiteSpace(currency) || currency.Length > MaxCurrencyLength)
        {
            return Fail<Plan>("currency_invalid", "A valid currency is required.", ErrorType.Validation);
        }

        return Result<Plan>.Success(new Plan(
            id,
            name.Trim(),
            interval,
            price,
            currency.Trim(),
            features ?? [],
            isActive));
    }

    public Result SetPrice(decimal price)
    {
        if (price < 0m)
        {
            return Fail("price_invalid", "The price must be zero or greater.", ErrorType.Validation);
        }

        Price = price;
        return Result.Success();
    }

    public Result SetActive(bool isActive)
    {
        IsActive = isActive;
        return Result.Success();
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
