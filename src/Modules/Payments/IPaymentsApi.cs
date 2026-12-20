using Lms.Modules.Payments.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Payments;

/// <summary>
/// Public facade for the Payments module. Other modules and <c>Lms.Api</c> depend
/// on this contract only; domain, persistence and handlers stay private.
/// </summary>
public interface IPaymentsApi
{
    Task<Result<CheckoutResponse>> CheckoutAsync(
        Guid userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<WebhookResult>> ProcessWebhookAsync(
        string eventId,
        string type,
        byte[] payload,
        string signature,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<PlanResponse>>> GetPlansAsync(CancellationToken cancellationToken = default);

    Task<Result<SubscriptionResponse>> SubscribeAsync(
        Guid userId,
        SubscriptionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<CurrentSubscriptionResponse?>> GetMySubscriptionAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result> CancelMySubscriptionAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<EarningsSummaryResponse>> GetEarningsAsync(
        Guid instructorId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResult<LedgerTransactionResponse>>> GetLedgerTransactionsAsync(
        Guid instructorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
