using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Notifications;
using Lms.Modules.Notifications.Data;
using Lms.Modules.Notifications.Domain;
using Lms.Modules.Notifications.Services;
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

namespace Lms.Notifications.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Notifications
/// database, in-memory sender/queue/log seams and header-based authentication.
/// </summary>
public sealed class NotificationsApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsNotificationsTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
    public InMemoryEmailSender Email { get; } = new();
    public InMemoryNotificationQueue Queue { get; } = new();
    public InMemoryNotificationDeliveryLog DeliveryLog { get; } = new();
    public InMemoryUserEmailProvider Emails { get; } = new();
    public NotificationEventCapture Events { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<NotificationDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<IEmailSender>(Email);
            services.AddSingleton<INotificationQueue>(Queue);
            services.AddSingleton<INotificationDeliveryLog>(DeliveryLog);
            services.AddSingleton<IUserEmailProvider>(Emails);

            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<NotificationsManager>();
            services.AddScoped<INotificationsApi>(provider => provider.GetRequiredService<NotificationsManager>());

            services.AddMediatR(configuration =>
                configuration.RegisterServicesFromAssembly(typeof(NotificationDbContext).Assembly));

            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<UserRegistered>, UserRegisteredCapture>();
            services.AddScoped<INotificationHandler<CertificateIssued>, CertificateIssuedCapture>();

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(NotificationsManager).Assembly);
        });
    }

    public IServiceScope CreateScope() => Services.CreateScope();

    public HttpClient ClientFor(Guid userId)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    public async Task PublishAsync<T>(T notification, CancellationToken cancellationToken = default) where T : INotification
    {
        using var scope = CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(notification, cancellationToken);
    }

    public async Task<Notification?> FindNotificationAsync(Guid id)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        return await repository.FindByIdAsync(id, CancellationToken.None);
    }

    public async Task<IReadOnlyList<Notification>> GetNotificationsAsync(Guid userId)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        return await repository.GetByUserAsync(userId, unreadOnly: null, cancellationToken: CancellationToken.None);
    }

    public async Task<int> CountUnreadAsync(Guid userId)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        return await repository.CountUnreadByUserAsync(userId, CancellationToken.None);
    }
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
}

public sealed class NotificationEventCapture
{
    public List<UserRegistered> UserRegistered { get; } = [];
    public List<CertificateIssued> CertificateIssued { get; } = [];
}

public sealed class UserRegisteredCapture(NotificationEventCapture capture) : INotificationHandler<UserRegistered>
{
    public Task Handle(UserRegistered notification, CancellationToken cancellationToken)
    {
        capture.UserRegistered.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class CertificateIssuedCapture(NotificationEventCapture capture) : INotificationHandler<CertificateIssued>
{
    public Task Handle(CertificateIssued notification, CancellationToken cancellationToken)
    {
        capture.CertificateIssued.Add(notification);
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

        var identity = new ClaimsIdentity(
        [
            new Claim("sub", userId.ToString()),
            new Claim("user_id", userId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        ], "Test");

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), "Test");
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
