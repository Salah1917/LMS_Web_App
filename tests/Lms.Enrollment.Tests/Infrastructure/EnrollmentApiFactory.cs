using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Enrollment;
using Lms.Modules.Enrollment.Data;
using Lms.Modules.Enrollment.Domain;
using Lms.Modules.Enrollment.Services;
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
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;
using EnrollmentCourseEnrolled = Lms.Modules.Enrollment.Domain.CourseEnrolled;

namespace Lms.Enrollment.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Enrollment
/// database, configurable cross-module seams and header-based authentication.
/// </summary>
public sealed class EnrollmentApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsEnrollmentTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
    public EnrollmentEventCapture Events { get; } = new();
    public InMemoryCourseCatalog Catalog { get; } = new();
    public InMemorySubscriptionAccess Subscriptions { get; } = new();
    public InMemoryUserRoleProvider Roles { get; } = new();
    public InMemoryProgressLookup Progress { get; } = new();
    public StubPaymentRefunder Refunder { get; } = new();
    public InMemoryAccessCache Cache { get; }
    public EnrollmentOptions Options { get; } = new();

    public EnrollmentApiFactory() => Cache = new InMemoryAccessCache(Clock);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<EnrollmentDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<ICourseCatalog>(Catalog);
            services.AddSingleton<ISubscriptionAccess>(Subscriptions);
            services.AddSingleton<IUserRoleProvider>(Roles);
            services.AddSingleton<IProgressLookup>(Progress);
            services.AddSingleton<IPaymentRefunder>(Refunder);
            services.AddSingleton<IAccessCache>(Cache);

            services.Configure<EnrollmentOptions>(options =>
            {
                options.RefundWindowDays = Options.RefundWindowDays;
                options.MaxProgressPercent = Options.MaxProgressPercent;
                options.AccessCacheTtlSeconds = Options.AccessCacheTtlSeconds;
                options.CheckoutUrl = Options.CheckoutUrl;
            });

            services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
            services.AddScoped<EnrollmentManager>();
            services.AddScoped<ICourseAccessService>(provider => provider.GetRequiredService<EnrollmentManager>());
            services.AddScoped<IEnrollmentApi>(provider => provider.GetRequiredService<EnrollmentManager>());

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(EnrollmentDbContext).Assembly));
            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<EnrollmentCourseEnrolled>, CourseEnrolledCapture>();
            services.AddScoped<INotificationHandler<EnrollmentRevoked>, EnrollmentRevokedCapture>();

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(EnrollmentManager).Assembly);
        });
    }

    public CourseAccessInfo SeedCourse(
        Guid courseId,
        Guid instructorId,
        decimal price = 0m,
        bool published = true,
        bool includedInSubscription = false,
        string title = "Test Course")
    {
        var course = new CourseAccessInfo(
            courseId,
            instructorId,
            title,
            courseId.ToString(),
            null,
            price,
            "USD",
            published,
            includedInSubscription);
        Catalog.Set(course);
        return course;
    }

    public void SetProgress(
        Guid userId,
        Guid courseId,
        decimal percent,
        DateTimeOffset? lastActivityAt = null,
        Guid? lastLessonId = null,
        DateTimeOffset? completedAt = null) =>
        Progress.Set(userId, courseId, new CourseProgressSnapshot(
            percent,
            lastLessonId,
            lastActivityAt ?? Clock.UtcNow,
            completedAt));

    public async Task<EnrollmentAggregate> SeedEnrollmentAsync(
        Guid userId,
        Guid courseId,
        EnrollmentSource source = EnrollmentSource.Free,
        string? paymentId = null,
        bool isInstructorSelfEnrollment = false)
    {
        if (source == EnrollmentSource.Purchase)
        {
            paymentId ??= Guid.NewGuid().ToString();
        }

        var created = EnrollmentAggregate.Create(
            userId,
            courseId,
            source,
            isInstructorSelfEnrollment,
            paymentId,
            Clock);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException(created.Error!.Description);
        }

        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEnrollmentRepository>();
        await repository.AddAsync(created.Value);
        return created.Value;
    }

    public async Task<EnrollmentAggregate?> GetEnrollmentAsync(Guid userId, Guid courseId)
    {
        using var scope = Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEnrollmentRepository>();
        return await repository.FindByUserAndCourseAsync(userId, courseId);
    }

    public async Task PublishPaymentSucceededAsync(Guid paymentId, Guid userId, Guid courseId)
    {
        using var scope = Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(new PaymentSucceeded(
            paymentId,
            userId,
            courseId,
            100m,
            "USD",
            Clock.UtcNow));
    }

    public async Task PublishPaymentRefundedAsync(Guid paymentId, Guid userId, Guid courseId, Guid enrollmentId)
    {
        using var scope = Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(new PaymentRefunded(
            Guid.NewGuid(),
            paymentId,
            enrollmentId,
            userId,
            courseId,
            100m,
            "USD",
            Clock.UtcNow));
    }

    public async Task<bool> CanAccessAsync(Guid userId, Guid courseId)
    {
        using var scope = Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IEnrollmentApi>();
        return await api.CanAccess(userId, courseId);
    }

    public async Task InvalidateAccessAsync(Guid userId, Guid courseId)
    {
        using var scope = Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IEnrollmentApi>();
        await api.InvalidateAccess(userId, courseId);
    }
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
}

public sealed class EnrollmentEventCapture
{
    public List<EnrollmentCourseEnrolled> Enrolled { get; } = [];
    public List<EnrollmentRevoked> Revoked { get; } = [];
}

public sealed class CourseEnrolledCapture(EnrollmentEventCapture capture) : INotificationHandler<EnrollmentCourseEnrolled>
{
    public Task Handle(EnrollmentCourseEnrolled notification, CancellationToken cancellationToken)
    {
        capture.Enrolled.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class EnrollmentRevokedCapture(EnrollmentEventCapture capture) : INotificationHandler<EnrollmentRevoked>
{
    public Task Handle(EnrollmentRevoked notification, CancellationToken cancellationToken)
    {
        capture.Revoked.Add(notification);
        return Task.CompletedTask;
    }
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
