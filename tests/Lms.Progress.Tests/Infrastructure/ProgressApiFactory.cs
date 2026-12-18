using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Progress;
using Lms.Modules.Progress.Data;
using Lms.Modules.Progress.Services;
using Lms.Api.Progress;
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

namespace Lms.Progress.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Progress database,
/// configurable lesson catalog/access seams and header-based authentication.
/// </summary>
public class ProgressApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsProgressTests_{Guid.NewGuid():N}";

    public ProgressApiFactory() : this(flushPositionsImmediately: true)
    {
    }

    public ProgressApiFactory(bool flushPositionsImmediately)
    {
        FlushPositionsImmediately = flushPositionsImmediately;
    }

    public bool FlushPositionsImmediately { get; }

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));

    public InMemoryCourseLessonCatalog Catalog { get; } = new();

    public StubEnrollmentAccess Access { get; } = new();

    public ProgressEventCapture Events { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<ProgressDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<ICourseLessonCatalog>(Catalog);
            services.AddSingleton<IEnrollmentAccess>(Access);
            services.AddSingleton<IProgressBuffer, BufferingProgressBuffer>();

            services.Configure<ProgressOptions>(options =>
            {
                options.FlushPositionsImmediately = FlushPositionsImmediately;
                options.FlushInterval = TimeSpan.FromHours(1);
            });

            services.AddScoped<IProgressRepository, ProgressRepository>();
            services.AddScoped<ProgressManager>();
            services.AddScoped<IProgressWriter>(provider => provider.GetRequiredService<ProgressManager>());
            services.AddScoped<IProgressApi>(provider => provider.GetRequiredService<ProgressManager>());
            services.AddSingleton<IProgressLookup, ProgressLookupAdapter>();

            services.AddMediatR(configuration =>
                configuration.RegisterServicesFromAssembly(typeof(ProgressDbContext).Assembly));

            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<LessonCompleted>, LessonCompletedCapture>();
            services.AddScoped<INotificationHandler<CourseCompleted>, CourseCompletedCapture>();

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(ProgressManager).Assembly);
        });
    }

    public IProgressBuffer Buffer => Services.GetRequiredService<IProgressBuffer>();

    public IServiceScope CreateScope() => Services.CreateScope();

    public void SeedCourse(
        Guid courseId,
        params (Guid LessonId, int DurationSeconds, int SectionSortOrder, int SortOrder)[] lessons)
    {
        Catalog.SetRange(lessons.Select(lesson => new CourseLessonInfo(
            lesson.LessonId,
            courseId,
            lesson.SectionSortOrder,
            lesson.SortOrder,
            lesson.DurationSeconds)));
    }

    public void SeedAccess(Guid userId, Guid courseId, bool allowed = true) =>
        Access.SetAllowed(userId, courseId, allowed);

    public async Task PublishQuizSubmittedAsync(
        Guid userId,
        Guid courseId,
        Guid? lessonId,
        Guid quizId,
        int score,
        int maxScore)
    {
        using var scope = CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new QuizSubmitted(Guid.NewGuid(), userId, courseId, lessonId, quizId, score, maxScore, Clock.UtcNow),
            CancellationToken.None);
    }
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
}

public sealed class ProgressEventCapture
{
    public List<LessonCompleted> LessonCompleted { get; } = [];

    public List<CourseCompleted> CourseCompleted { get; } = [];
}

public sealed class LessonCompletedCapture(ProgressEventCapture capture) : INotificationHandler<LessonCompleted>
{
    public Task Handle(LessonCompleted notification, CancellationToken cancellationToken)
    {
        capture.LessonCompleted.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class CourseCompletedCapture(ProgressEventCapture capture) : INotificationHandler<CourseCompleted>
{
    public Task Handle(CourseCompleted notification, CancellationToken cancellationToken)
    {
        capture.CourseCompleted.Add(notification);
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