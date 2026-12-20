using System.Text.Json.Serialization;

namespace Lms.Modules.Payments.Contracts;

/// <summary>Instructor earnings summary.</summary>
public sealed record EarningsSummaryResponse(
    [property: JsonPropertyName("total_gross")] decimal TotalGross,
    [property: JsonPropertyName("total_earned")] decimal TotalEarned,
    [property: JsonPropertyName("pending")] decimal Pending,
    [property: JsonPropertyName("paid_out")] decimal PaidOut);

/// <summary>One ledger transaction returned to instructors.</summary>
public sealed record LedgerTransactionResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("payment_id")] Guid? PaymentId,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("gross")] decimal Gross,
    [property: JsonPropertyName("platform_fee_percent")] decimal PlatformFeePercent,
    [property: JsonPropertyName("platform_fee")] decimal PlatformFee,
    [property: JsonPropertyName("instructor_share")] decimal InstructorShare,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("reason")] string? Reason,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);
