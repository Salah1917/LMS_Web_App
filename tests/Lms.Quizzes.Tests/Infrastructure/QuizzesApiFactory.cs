using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Quizzes;
using Lms.Modules.Quizzes.Data;
using Lms.Modules.Quizzes.Services;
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

namespace Lms.Quizzes.Tests.Infrastructure;

public class QuizzesApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsQuizzesTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
    public TestQuizAccess Access { get; } = new();
    public TestLessonCompletion Completion { get; } = new();
    public QuizEventCapture Events { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<QuizzesDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<IQuizLessonAccess>(Access);
            services.AddSingleton<IQuizLessonCompletion>(Completion);
            services.AddScoped<IQuizRepository, QuizRepository>();
            services.AddScoped<QuizzesManager>();
            services.AddScoped<IQuizzesApi>(provider => provider.GetRequiredService<QuizzesManager>());
            services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(QuizzesDbContext).Assembly));

            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<QuizSubmitted>, QuizSubmittedCapture>();

            services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(QuizzesManager).Assembly);
        });
    }

    public HttpClient ClientFor(Guid userId)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    public IServiceScope CreateScope() => Services.CreateScope();
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
}

public sealed class TestQuizAccess : IQuizLessonAccess
{
    private readonly HashSet<Guid> _students = [];
    private readonly HashSet<Guid> _owners = [];

    public void AllowStudent(Guid userId, Guid courseId) => _students.Add(userId);
    public void AllowOwner(Guid userId, Guid courseId) => _owners.Add(userId);

    public Task<bool> CanAccessCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_students.Contains(userId));

    public Task<bool> IsInstructorOwnerAsync(Guid instructorId, Guid courseId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_owners.Contains(instructorId));
}

public sealed class TestLessonCompletion : IQuizLessonCompletion
{
    public List<(Guid UserId, Guid LessonId)> Calls { get; } = [];

    public Task CompleteLessonAsync(Guid userId, Guid lessonId, CancellationToken cancellationToken = default)
    {
        Calls.Add((userId, lessonId));
        return Task.CompletedTask;
    }
}

public sealed class QuizEventCapture
{
    public List<QuizSubmitted> Submissions { get; } = [];
}

public sealed class QuizSubmittedCapture(QuizEventCapture capture) : INotificationHandler<QuizSubmitted>
{
    public Task Handle(QuizSubmitted notification, CancellationToken cancellationToken)
    {
        capture.Submissions.Add(notification);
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

        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
    }
}
