using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Payments;
using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Domain;
using Lms.Modules.Payments.Services;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lms.Payments.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Payments
/// database, configurable cross-module seams and header-based authentication.
/// </summary>
public sealed class PaymentsApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsPaymentsTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
    public PaymentsEventCapture Events { get; } = new();
    public InMemoryCourseCatalog Catalog { get; } = new();
    public StubPaymentGateway Gateway { get; } = new();
    public StubCouponValidator Coupons { get; } = new();
    public StubEnrollmentChecker EnrollmentChecker { get; } = new();
    public TestWebhookSignatureVerifier SignatureVerifier { get; } = new();
    public PaymentsOptions Options { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<PaymentsDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<ICourseCatalog>(Catalog);
            services.AddSingleton<IEnrollmentChecker>(EnrollmentChecker);
            services.AddSingleton<IPaymentGateway>(Gateway);
            services.AddSingleton<ICouponValidator>(Coupons);
            services.AddSingleton<IWebhookSignatureVerifier>(SignatureVerifier);
            services.AddSingleton<IWebhookEventStore, InMemoryWebhookEventStore>();

            services.Configure<PaymentsOptions>(options =>
            {
                options.PlatformFeePercent = Options.PlatformFeePercent;
                options.PastDueGraceDays = Options.PastDueGraceDays;
                options.WebhookSecret = Options.WebhookSecret;
                options.SecretKey = Options.SecretKey;
            });

            services.AddSingleton<IRefundProcessor, RefundProcessor>();
            services.AddScoped<IPaymentRepository, PaymentRepository>();
            services.AddScoped<PaymentsManager>();
            services.AddScoped<IPaymentsApi>(provider => provider.GetRequiredService<PaymentsManager>());

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PaymentsDbContext).Assembly));
            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<PaymentSucceeded>, PaymentSucceededCapture>();
            services.AddScoped<INotificationHandler<PaymentFailed>, PaymentFailedCapture>();
            services.AddScoped<INotificationHandler<SubscriptionPastDue>, SubscriptionPastDueCapture>();

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(PaymentsManager).Assembly);
        });
    }

    public CoursePriceInfo SeedCourse(
        Guid courseId,
        Guid instructorId,
        decimal price = 49.99m,
        bool published = true,
        bool includedInSubscription = false,
        string title = "Test Course")
    {
        var course = new CoursePriceInfo(
            courseId,
            instructorId,
            title,
            price,
            "USD",
            published,
            includedInSubscription);
        Catalog.Set(course);
        return course;
    }

    public Plan SeedPlan(
        Guid planId,
        PlanInterval interval = PlanInterval.Monthly,
        decimal price = 9.99m,
        string currency = "USD",
        string name = "Monthly",
        params string[] features)
    {
        var plan = Plan.Create(planId, name, interval, price, currency, features, true);
        if (!plan.IsSuccess)
        {
            throw new InvalidOperationException(plan.Error!.Description);
        }

        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        repository.AddAsync(plan.Value).GetAwaiter().GetResult();
        return plan.Value;
    }

    public Coupon SeedCoupon(
        Guid couponId,
        string code,
        CouponType type,
        decimal value,
        DateTimeOffset? expiresAt = null,
        int maxUses = 0)
    {
        var coupon = Coupon.Create(couponId, code, type, value, expiresAt, maxUses, clock: Clock);
        if (!coupon.IsSuccess)
        {
            throw new InvalidOperationException(coupon.Error!.Description);
        }

        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        repository.AddAsync(coupon.Value).GetAwaiter().GetResult();
        return coupon.Value;
    }

    public async Task<Payment> SeedPendingPaymentAsync(
        Guid userId,
        Guid? courseId,
        decimal amount,
        string? paymentIntentId,
        IClock? clock = null)
    {
        var created = Payment.CreatePending(userId, courseId, amount, "USD", PaymentSource.Checkout, amount, clock: clock);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException(created.Error!.Description);
        }

        var payment = created.Value;
        if (!string.IsNullOrWhiteSpace(paymentIntentId))
        {
            payment.SetPaymentIntentId(paymentIntentId);
        }

        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        await repository.AddAsync(payment);
        return payment;
    }

    public async Task<Subscription> SeedSubscriptionAsync(
        Guid userId,
        Guid planId,
        string stripeSubscriptionId,
        DateTimeOffset periodEnd,
        SubscriptionStatus status = SubscriptionStatus.Incomplete)
    {
        var created = Subscription.CreateIncomplete(userId, planId, stripeSubscriptionId, Clock.UtcNow, periodEnd);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException(created.Error!.Description);
        }

        var subscription = created.Value;
        if (status == SubscriptionStatus.Active)
        {
            subscription.Activate(Clock);
        }
        else if (status == SubscriptionStatus.PastDue)
        {
            subscription.MarkPastDue(Clock);
        }

        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        await repository.AddAsync(subscription);
        return subscription;
    }

    public async Task<Payment?> FindPaymentByIntentIdAsync(string intentId)
    {
        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        return await repository.FindByPaymentIntentIdAsync(intentId);
    }

    public async Task<Payment?> FindPaymentAsync(Guid id)
    {
        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        return await repository.FindByIdAsync(id);
    }

    public async Task<bool> IsEnrolledAsync(Guid userId, Guid courseId)
    {
        using var scope = Services.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IEnrollmentChecker>();
        return await checker.IsEnrolledAsync(userId, courseId);
    }

    public Task<HttpResponseMessage> PostWebhookAsync(
        string eventId,
        string type,
        string? paymentIntentId = null,
        string? subscriptionId = null,
        string? payloadJson = null)
    {
        var client = CreateClient();
        payloadJson ??= $"{{\"event_id\":\"{eventId}\",\"type\":\"{type}\",\"payment_intent_id\":\"{paymentIntentId}\",\"subscription_id\":\"{subscriptionId}\"}}";
        var content = new StringContent(payloadJson, System.Text.Encoding.UTF8, "application/json");
        return client.PostAsync("/api/payments/webhook", content);
    }

    public async Task<Subscription?> FindSubscriptionAsync(Guid id)
    {
        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        return await repository.FindSubscriptionByIdAsync(id);
    }
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
}

public sealed class PaymentsEventCapture
{
    public List<PaymentSucceeded> Succeeded { get; } = [];
    public List<PaymentFailed> Failed { get; } = [];
    public List<SubscriptionPastDue> PastDue { get; } = [];
}

public sealed class PaymentSucceededCapture(PaymentsEventCapture capture) : INotificationHandler<PaymentSucceeded>
{
    public Task Handle(PaymentSucceeded notification, CancellationToken cancellationToken)
    {
        capture.Succeeded.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class PaymentFailedCapture(PaymentsEventCapture capture) : INotificationHandler<PaymentFailed>
{
    public Task Handle(PaymentFailed notification, CancellationToken cancellationToken)
    {
        capture.Failed.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class SubscriptionPastDueCapture(PaymentsEventCapture capture) : INotificationHandler<SubscriptionPastDue>
{
    public Task Handle(SubscriptionPastDue notification, CancellationToken cancellationToken)
    {
        capture.PastDue.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class TestWebhookSignatureVerifier : IWebhookSignatureVerifier
{
    public bool FailSignature { get; set; }
    public bool Verify(string payload, string signature, string secret) => !FailSignature;
}

public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User-Id", out var values) ||
            !Guid.TryParse(values.FirstOrDefault(), out var userId))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity([new Claim("sub", userId.ToString())], "Test");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), "Test");
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
