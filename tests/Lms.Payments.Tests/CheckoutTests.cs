using System.Net;
using System.Net.Http.Json;
using Lms.Modules.Payments.Contracts;
using Lms.Modules.Payments.Services;
using Lms.Payments.Tests.Infrastructure;
using Xunit;

namespace Lms.Payments.Tests;

public sealed class CheckoutTests(PaymentsApiFactory factory) : IClassFixture<PaymentsApiFactory>
{
    [Fact]
    public async Task Checkout_PublishedCourse_CreatesPaymentIntentAndReturnsSecret()
    {
        var userId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, instructorId, price: 49.99m);
        var callsBefore = factory.Gateway.CreatePaymentIntentCallCount;

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/payments/checkout", new CheckoutRequest(courseId, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CheckoutResponse>();
        Assert.NotNull(body);
        Assert.Equal("purchase", body.Source);
        Assert.Equal(49.99m, body.Amount);
        Assert.NotNull(body.PaymentIntentId);
        Assert.NotNull(body.ClientSecret);
        Assert.Equal(callsBefore + 1, factory.Gateway.CreatePaymentIntentCallCount);

        var payment = await factory.FindPaymentByIntentIdAsync(body.PaymentIntentId!);
        Assert.NotNull(payment);
        Assert.Equal(49.99m, payment.Amount);
    }

    [Fact]
    public async Task Checkout_100PercentCoupon_SkipsIntentAndPublishesPaymentSucceeded()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        factory.Coupons.Set("FREE", new CouponResult(true, 49.99m, null, null));
        var callsBefore = factory.Gateway.CreatePaymentIntentCallCount;

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/payments/checkout", new CheckoutRequest(courseId, "FREE"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CheckoutResponse>();
        Assert.NotNull(body);
        Assert.Equal("coupon", body.Source);
        Assert.Equal(0m, body.Amount);
        Assert.Equal(callsBefore, factory.Gateway.CreatePaymentIntentCallCount);
        Assert.Single(factory.Events.Succeeded);
        Assert.Equal(courseId, factory.Events.Succeeded[0].CourseId);
    }

    [Fact]
    public async Task Checkout_AlreadyEnrolled_Returns409()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid());
        factory.EnrollmentChecker.SetEnrolled(userId, courseId, true);

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/payments/checkout", new CheckoutRequest(courseId, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, factory.Gateway.CreatePaymentIntentCallCount);
    }

    [Fact]
    public async Task Checkout_InvalidCoupon_Returns422()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        factory.Coupons.Set("BAD", new CouponResult(false, 0m, "coupon_not_found", "The coupon code was not found."));

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/payments/checkout", new CheckoutRequest(courseId, "BAD"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("coupon_not_found", problem.Code);
    }

    [Fact]
    public async Task Checkout_UnpublishedCourse_Returns404()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m, published: false);

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/payments/checkout", new CheckoutRequest(courseId, null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_GatewayFailure_Returns500AndMarksPaymentFailed()
    {
        var userId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        factory.SeedCourse(courseId, Guid.NewGuid(), price: 49.99m);
        factory.Gateway.FailNextPaymentIntent = true;

        using var client = CreateClientFor(userId);
        var response = await client.PostAsJsonAsync("/api/payments/checkout", new CheckoutRequest(courseId, null));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Single(factory.Events.Failed);
    }

    private HttpClient CreateClientFor(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    private sealed class ProblemResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("code")]
        public string? Code { get; set; }
    }

    private static async Task<ProblemResponse> ReadProblemAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return System.Text.Json.JsonSerializer.Deserialize<ProblemResponse>(content)!;
    }
}