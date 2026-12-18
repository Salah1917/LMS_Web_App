using System.Net;
using System.Text.Json;
using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Domain;
using Lms.Payments.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Lms.Payments.Tests;

public sealed class WebhookTests(PaymentsApiFactory factory) : IClassFixture<PaymentsApiFactory>
{
    [Fact]
    public async Task Webhook_PaymentIntentSucceeded_MarksSucceededAndPublishesPaymentSucceeded()
    {
        var userId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId, price: 49.99m);
        var payment = await factory.SeedPendingPaymentAsync(userId, courseId, 49.99m, "pi_succeeded");
        factory.Events.Succeeded.Clear();
        var ledgerBefore = await CountLedgerAsync(instructorId);

        var response = await factory.PostWebhookAsync("evt_1", "payment_intent.succeeded", paymentIntentId: "pi_succeeded");

        AssertOk(response);
        var updated = await factory.FindPaymentAsync(payment.Id);
        Assert.NotNull(updated);
        Assert.Equal(PaymentStatus.Succeeded, updated.Status);
        Assert.Equal(payment.Id, factory.Events.Succeeded[0].PaymentId);
        Assert.Equal(ledgerBefore + 1, await CountLedgerAsync(instructorId));
    }

    [Fact]
    public async Task Webhook_DuplicateEvent_Returns200WithoutReprocessing()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        var payment = await factory.SeedPendingPaymentAsync(userId, courseId, 49.99m, "pi_dup");
        var before = factory.Events.Succeeded.Count;

        var first = await factory.PostWebhookAsync("evt_dup", "payment_intent.succeeded", paymentIntentId: "pi_dup");
        var duplicate = await factory.PostWebhookAsync("evt_dup", "payment_intent.succeeded", paymentIntentId: "pi_dup");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Equal(before + 1, factory.Events.Succeeded.Count);
    }

    [Fact]
    public async Task Webhook_InvalidSignature_Returns400()
    {
        factory.SignatureVerifier.FailSignature = true;
        try
        {
            var response = await factory.PostWebhookAsync("evt_bad", "payment_intent.succeeded", paymentIntentId: "pi_x");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            factory.SignatureVerifier.FailSignature = false;
        }
    }

    [Fact]
    public async Task Webhook_PaymentFailed_MarksFailedAndPublishesPaymentFailed()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        var payment = await factory.SeedPendingPaymentAsync(userId, courseId, 49.99m, "pi_fail");

        var response = await factory.PostWebhookAsync("evt_fail", "payment_intent.payment_failed", paymentIntentId: "pi_fail");

        AssertOk(response);
        var updated = await factory.FindPaymentAsync(payment.Id);
        Assert.NotNull(updated);
        Assert.Equal(PaymentStatus.Failed, updated.Status);
        Assert.Single(factory.Events.Failed);
    }

    [Fact]
    public async Task Webhook_InvoicePaid_ActivatesSubscription()
    {
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        factory.SeedPlan(planId);
        var subscription = await factory.SeedSubscriptionAsync(userId, planId, "sub_paid", factory.Clock.UtcNow.AddDays(30));
        Assert.Equal(SubscriptionStatus.Incomplete, subscription.Status);

        var response = await factory.PostWebhookAsync("evt_inv_paid", "invoice.paid", subscriptionId: "sub_paid");

        AssertOk(response);
        var updated = await factory.FindSubscriptionAsync(subscription.Id);
        Assert.NotNull(updated);
        Assert.Equal(SubscriptionStatus.Active, updated.Status);
    }

    [Fact]
    public async Task Webhook_InvoicePaymentFailed_SetsPastDueAndPublishesSubscriptionPastDue()
    {
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        factory.SeedPlan(planId);
        var subscription = await factory.SeedSubscriptionAsync(userId, planId, "sub_pastdue", factory.Clock.UtcNow.AddDays(30));
        Assert.Equal(SubscriptionStatus.Incomplete, subscription.Status);

        var response = await factory.PostWebhookAsync("evt_inv_fail", "invoice.payment_failed", subscriptionId: "sub_pastdue");

        AssertOk(response);
        var updated = await factory.FindSubscriptionAsync(subscription.Id);
        Assert.NotNull(updated);
        Assert.Equal(SubscriptionStatus.PastDue, updated.Status);
        Assert.Single(factory.Events.PastDue);
    }

    [Fact]
    public async Task Webhook_CustomerSubscriptionDeleted_CancelsSubscription()
    {
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        factory.SeedPlan(planId);
        var subscription = await factory.SeedSubscriptionAsync(userId, planId, "sub_cancel", factory.Clock.UtcNow.AddDays(30));
        subscription.Activate(factory.Clock);
        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
            await repository.SaveChangesAsync();
        }

        var response = await factory.PostWebhookAsync("evt_cancel", "customer.subscription.deleted", subscriptionId: "sub_cancel");

        AssertOk(response);
        var updated = await factory.FindSubscriptionAsync(subscription.Id);
        Assert.NotNull(updated);
        Assert.Equal(SubscriptionStatus.Canceled, updated.Status);
    }

    private static void AssertOk(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new Xunit.Sdk.XunitException(
                $"Expected OK but got {(int)response.StatusCode} {response.StatusCode}: {response.Content.ReadAsStringAsync().GetAwaiter().GetResult()}");
        }
    }

    private async Task<int> CountLedgerAsync(Guid instructorId)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        var entries = await repository.GetLedgerEntriesAsync(instructorId, null, null);
        return entries.Count;
    }
}
