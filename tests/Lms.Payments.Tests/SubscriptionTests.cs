using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Payments.Contracts;
using Lms.Modules.Payments.Domain;
using Lms.Payments.Tests.Infrastructure;
using Xunit;

namespace Lms.Payments.Tests;

public sealed class SubscriptionTests(PaymentsApiFactory factory) : IClassFixture<PaymentsApiFactory>
{
    [Fact]
    public async Task GetPlans_ReturnsActivePlans()
    {
        var monthlyId = Guid.NewGuid();
        var yearlyId = Guid.NewGuid();
        factory.SeedPlan(monthlyId, PlanInterval.Monthly, 9.99m, "Monthly");
        factory.SeedPlan(yearlyId, PlanInterval.Yearly, 99m, "Yearly");

        using var client = CreateClientFor(Guid.NewGuid());
        var response = await client.GetAsync("/api/plans");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var plans = await response.Content.ReadFromJsonAsync<PlanResponse[]>();
        Assert.NotNull(plans);
        Assert.Contains(plans, p => p.PlanId == monthlyId && p.Interval == "Monthly");
        Assert.Contains(plans, p => p.PlanId == yearlyId && p.Interval == "Yearly");
    }

    [Fact]
    public async Task Subscribe_CreatesIncompleteSubscriptionAndReturnsClientSecret()
    {
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        factory.SeedPlan(planId);

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/subscriptions", new SubscriptionRequest(planId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SubscriptionResponse>();
        Assert.NotNull(body);
        Assert.Equal("incomplete", body.Status);
        Assert.NotNull(body.ClientSecret);

        var current = await client.GetAsync("/api/subscriptions/me");
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        var sub = await current.Content.ReadFromJsonAsync<CurrentSubscriptionResponse>();
        Assert.NotNull(sub);
        Assert.Equal(planId, sub.PlanId);
        Assert.Equal("Incomplete", sub.Status);
    }

    [Fact]
    public async Task Subscribe_DuplicateActiveSubscription_Returns409()
    {
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        factory.SeedPlan(planId);
        await factory.SeedSubscriptionAsync(userId, planId, "sub_active", factory.Clock.UtcNow.AddDays(30), SubscriptionStatus.Active);

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/subscriptions", new SubscriptionRequest(planId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CancelMe_SetsCancelAtPeriodEnd()
    {
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        factory.SeedPlan(planId);
        await factory.SeedSubscriptionAsync(userId, planId, "sub_cancel2", factory.Clock.UtcNow.AddDays(30), SubscriptionStatus.Active);

        using var client = CreateClientFor(userId);
        var cancel = await client.DeleteAsync("/api/subscriptions/me");
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);

        var current = await client.GetAsync("/api/subscriptions/me");
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        var sub = await current.Content.ReadFromJsonAsync<CurrentSubscriptionResponse>();
        Assert.NotNull(sub);
        Assert.True(sub.CancelAtPeriodEnd);
        Assert.Equal("Active", sub.Status);
    }

    [Fact]
    public async Task CancelMe_WithoutSubscription_Returns404()
    {
        using var client = CreateClientFor(Guid.NewGuid());
        var response = await client.DeleteAsync("/api/subscriptions/me");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateClientFor(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }
}