using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Payments.Domain;

/// <summary>
/// Append-only instructor earnings ledger. Rows are never mutated or deleted;
/// reversals are new rows with <see cref="LedgerEntryType.Reversal"/>. Balances
/// are sums over ledger rows.
/// </summary>
public sealed class LedgerEntry : Entity<Guid>
{
    public const int MaxReasonLength = 200;

    // EF Core constructor
    private LedgerEntry() : base(Guid.Empty) { }

    private LedgerEntry(
        Guid id,
        Guid instructorId,
        Guid? paymentId,
        LedgerEntryType type,
        decimal gross,
        decimal platformFeePercent,
        decimal platformFee,
        decimal instructorShare,
        LedgerEntryStatus status,
        string? reason,
        DateTimeOffset createdAt)
        : base(id)
    {
        InstructorId = instructorId;
        PaymentId = paymentId;
        Type = type;
        Gross = gross;
        PlatformFeePercent = platformFeePercent;
        PlatformFee = platformFee;
        InstructorShare = instructorShare;
        Status = status;
        Reason = reason;
        CreatedAt = createdAt;
    }

    public Guid InstructorId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public LedgerEntryType Type { get; private set; }
    public decimal Gross { get; private set; }
    public decimal PlatformFeePercent { get; private set; }
    public decimal PlatformFee { get; private set; }
    public decimal InstructorShare { get; private set; }
    public LedgerEntryStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static LedgerEntry CreateEarned(
        Guid instructorId,
        Guid? paymentId,
        decimal gross,
        decimal platformFeePercent,
        IClock? clock = null)
    {
        clock ??= new SystemClock();

        var platformFee = Math.Round(gross * platformFeePercent / 100m, 2, MidpointRounding.AwayFromZero);
        var instructorShare = Math.Round(gross - platformFee, 2, MidpointRounding.AwayFromZero);

        return new LedgerEntry(
            Guid.NewGuid(),
            instructorId,
            paymentId,
            LedgerEntryType.Earned,
            gross,
            platformFeePercent,
            platformFee,
            instructorShare,
            LedgerEntryStatus.Pending,
            reason: null,
            clock.UtcNow);
    }

    public static LedgerEntry CreateReversal(
        Guid instructorId,
        Guid? paymentId,
        decimal gross,
        decimal platformFeePercent,
        string reason,
        IClock? clock = null)
    {
        clock ??= new SystemClock();

        var platformFee = Math.Round(gross * platformFeePercent / 100m, 2, MidpointRounding.AwayFromZero);
        var instructorShare = Math.Round(gross - platformFee, 2, MidpointRounding.AwayFromZero);

        return new LedgerEntry(
            Guid.NewGuid(),
            instructorId,
            paymentId,
            LedgerEntryType.Reversal,
            -gross,
            platformFeePercent,
            -platformFee,
            -instructorShare,
            LedgerEntryStatus.Pending,
            reason,
            clock.UtcNow);
    }

    public Result MarkPaidOut()
    {
        if (Status == LedgerEntryStatus.PaidOut)
        {
            return Result.Success();
        }
        if (Type == LedgerEntryType.Reversal)
        {
            return Fail("reversal_not_payoutable", "A reversal entry cannot be paid out.", ErrorType.Conflict);
        }

        Status = LedgerEntryStatus.PaidOut;
        return Result.Success();
    }

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
