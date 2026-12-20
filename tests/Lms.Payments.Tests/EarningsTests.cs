using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Payments.Contracts;
using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Domain;
using Lms.Modules.Payments.Services;
using Lms.Payments.Tests.Infrastructure;
using Lms.SharedKernel.Common;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Lms.Payments.Tests;

public sealed class EarningsTests(PaymentsApiFactory factory) : IClassFixture<PaymentsApiFactory>
{
    [Fact]
    public async Task PaymentSucceeded_CreatesPendingLedgerEntryWithFees()
    {
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId, price: 100m);
        var payment = await factory.SeedPendingPaymentAsync(Guid.NewGuid(), courseId, 100m, "pi_earn");
        var entriesBefore = await LedgerCountAsync(instructorId);

        var response = await factory.PostWebhookAsync("evt_earn", "payment_intent.succeeded", paymentIntentId: "pi_earn");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var entries = await LedgerEntriesAsync(instructorId);
        Assert.Equal(entriesBefore + 1, entries.Count);
        var entry = entries.Last();
        Assert.Equal(LedgerEntryType.Earned, entry.Type);
        Assert.Equal(100m, entry.Gross);
        Assert.Equal(20m, entry.PlatformFee);
        Assert.Equal(80m, entry.InstructorShare);
        Assert.Equal(payment.Id, entry.PaymentId);
        Assert.Equal(LedgerEntryStatus.Pending, entry.Status);
    }

    [Fact]
    public async Task Refund_AppendsReversingLedgerRowAndIsIdempotent()
    {
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId, price: 100m);
        var payment = await factory.SeedPendingPaymentAsync(Guid.NewGuid(), courseId, 100m, "pi_ref");
        await factory.PostWebhookAsync("evt_ref_earn", "payment_intent.succeeded", paymentIntentId: "pi_ref");

        await RefundAndPublishAsync(payment.Id, payment.Amount, "changed mind");

        var entries = await LedgerEntriesAsync(instructorId);
        Assert.Equal(2, entries.Count);
        Assert.Contains(entries, e => e.Type == LedgerEntryType.Earned && e.Gross == 100m);
        Assert.Contains(entries, e => e.Type == LedgerEntryType.Reversal && e.Gross == -100m && e.InstructorShare == -80m);

        // Idempotency: publishing PaymentRefunded again must not add another reversal.
        await PublishPaymentRefundedAsync(payment.Id);
        Assert.Equal(2, (await LedgerEntriesAsync(instructorId)).Count);
    }

    [Fact]
    public async Task EarningsSummary_SumsPendingAndReversals()
    {
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId, price: 100m);
        var payment = await factory.SeedPendingPaymentAsync(Guid.NewGuid(), courseId, 100m, "pi_sum");
        await factory.PostWebhookAsync("evt_sum", "payment_intent.succeeded", paymentIntentId: "pi_sum");
        await RefundAndPublishAsync(payment.Id, payment.Amount, "refund");

        using var client = CreateClientFor(instructorId);
        var response = await client.GetAsync("/api/instructor/earnings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<EarningsSummaryResponse>();
        Assert.NotNull(summary);
        Assert.Equal(0m, summary.TotalGross);
        Assert.Equal(0m, summary.TotalEarned);
        Assert.Equal(0m, summary.Pending);
        Assert.Equal(0m, summary.PaidOut);
    }

    [Fact]
    public async Task EarningsTransactions_PaginatesAndMapsFields()
    {
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId, price: 50m);
        for (var i = 0; i < 3; i++)
        {
            var payment = await factory.SeedPendingPaymentAsync(Guid.NewGuid(), courseId, 50m, $"pi_list_{i}");
            await factory.PostWebhookAsync($"evt_list_{i}", "payment_intent.succeeded", paymentIntentId: $"pi_list_{i}");
        }

        using var client = CreateClientFor(instructorId);
        var page1 = await client.GetAsync("/api/instructor/earnings/transactions?page=1&page_size=2");
        Assert.Equal(HttpStatusCode.OK, page1.StatusCode);
        var page = await page1.Content.ReadFromJsonAsync<PagedResult<LedgerTransactionResponse>>();
        Assert.NotNull(page);
        Assert.Equal(2, page!.Items.Count);
        Assert.Equal(3, page.TotalCount);
    }

    private HttpClient CreateClientFor(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    private async Task<int> LedgerCountAsync(Guid instructorId) => (await LedgerEntriesAsync(instructorId)).Count;

    private async Task<List<LedgerEntry>> LedgerEntriesAsync(Guid instructorId)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        return (await repository.GetLedgerEntriesAsync(instructorId, null, null)).ToList();
    }

    private async Task<Payment> GetPaymentAsync(Guid paymentId)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        var payment = await repository.FindByIdAsync(paymentId);
        Assert.NotNull(payment);
        return payment!;
    }

    private async Task RefundAndPublishAsync(Guid paymentId, decimal amount, string reason)
    {
        using var scope = factory.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<IRefundProcessor>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var outcome = await processor.RefundAsync(new RefundInput(paymentId, amount, reason));
        Assert.True(outcome.Success);

        var payment = await GetPaymentAsync(paymentId);
        await publisher.Publish(new Lms.SharedKernel.Events.PaymentRefunded(
            Guid.Parse(outcome.RefundId!),
            paymentId,
            Guid.Empty,
            payment.UserId,
            payment.CourseId!.Value,
            amount,
            "USD",
            factory.Clock.UtcNow));
    }

    private async Task PublishPaymentRefundedAsync(Guid paymentId)
    {
        using var scope = factory.Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var payment = await GetPaymentAsync(paymentId);
        await publisher.Publish(new Lms.SharedKernel.Events.PaymentRefunded(
            Guid.NewGuid(),
            paymentId,
            Guid.Empty,
            payment.UserId,
            payment.CourseId!.Value,
            100m,
            "USD",
            factory.Clock.UtcNow));
    }

    private Task<HttpResponseMessage> GetAsync(string url, Guid userId)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client.GetAsync(url);
    }
}
