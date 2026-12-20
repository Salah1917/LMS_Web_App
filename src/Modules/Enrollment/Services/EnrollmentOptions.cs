namespace Lms.Modules.Enrollment.Services;

/// <summary>Configurable Enrollment policy and integration defaults.</summary>
public sealed class EnrollmentOptions
{
    public const string SectionName = "Enrollment";

    /// <summary>Refunds are allowed only within this many days of enrollment.</summary>
    public int RefundWindowDays { get; set; } = 7;

    /// <summary>Course progress must be strictly below this percentage.</summary>
    public decimal MaxProgressPercent { get; set; } = 20m;

    /// <summary>Access guard results are cached for this many seconds.</summary>
    public int AccessCacheTtlSeconds { get; set; } = 60;

    /// <summary>Checkout location returned for paid courses.</summary>
    public string CheckoutUrl { get; set; } = "/api/payments/checkout";
}
