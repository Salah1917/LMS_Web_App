using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Analytics;
using Lms.Modules.Analytics.Data;
using Lms.Modules.Analytics.Domain;
using Lms.Modules.Analytics.Services;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lms.Analytics.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Analytics
/// database, in-memory seams and header-based authentication.
/// </summary>
public sealed class AnalyticsApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsAnalyticsTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
    public InMemoryCacheProvider Cache { get; } = new();
    public InMemoryStudentProfileProvider StudentProfiles { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<AnalyticsDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<ICacheProvider>(Cache);
            services.AddSingleton<IStudentProfileProvider>(StudentProfiles);
            services.AddSingleton<IPlatformStatsProvider, DefaultPlatformStatsProvider>();
            services.AddSingleton<ICsvExportService, CsvExportService>();

            services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
            services.AddScoped<AnalyticsManager>();
            services.AddScoped<IAnalyticsApi>(provider => provider.GetRequiredService<AnalyticsManager>());

            services.AddMediatR(configuration =>
                configuration.RegisterServicesFromAssembly(typeof(AnalyticsDbContext).Assembly));

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization(options =>
            {
                options.AddPolicy("Admin", policy => policy
                    .RequireAuthenticatedUser()
                    .RequireClaim("role", "admin"));
                options.AddPolicy("Instructor", policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(context =>
                        context.User.HasClaim("role", "instructor") ||
                        context.User.HasClaim("role", "admin")));
            });
            services.AddControllers().AddApplicationPart(typeof(AnalyticsManager).Assembly);
        });
    }

    public IServiceScope CreateScope() => Services.CreateScope();

    public HttpClient ClientFor(Guid userId, string? role = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        if (role is not null)
        {
            client.DefaultRequestHeaders.Add("X-Test-User-Role", role);
        }
        return client;
    }

    public async Task PublishAsync<T>(T notification, CancellationToken cancellationToken = default) where T : INotification
    {
        using var scope = CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(notification, cancellationToken);
    }

    public async Task<CourseMetrics?> FindCourseMetricsAsync(Guid courseId)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAnalyticsRepository>();
        return await repository.GetCourseMetricsAsync(courseId, CancellationToken.None);
    }

    public async Task<IReadOnlyList<DailyEnrollment>> GetDailyEnrollmentsAsync(
        Guid? courseId,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAnalyticsRepository>();
        return await repository.GetDailyEnrollmentsAsync(courseId, from, to, CancellationToken.None);
    }
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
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

        var claims = new List<Claim>
        {
            new("sub", userId.ToString()),
            new("user_id", userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };

        if (Request.Headers.TryGetValue("X-Test-User-Role", out var roleValues))
        {
            claims.Add(new Claim("role", roleValues.FirstOrDefault()!));
        }

        var identity = new ClaimsIdentity(claims, "Test");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), "Test");
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
