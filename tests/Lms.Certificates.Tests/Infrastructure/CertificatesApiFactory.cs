using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Certificates;
using Lms.Modules.Certificates.Data;
using Lms.Modules.Certificates.Domain;
using Lms.Modules.Certificates.Services;
using Lms.SharedKernel.Common;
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

namespace Lms.Certificates.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Certificates database,
/// configurable cross-module seams and header-based authentication.
/// </summary>
public sealed class CertificatesApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsCertificatesTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
    public StubMetadataProvider Metadata { get; } = new();
    public StubRequiredQuizzes RequiredQuizzes { get; } = new();
    public InMemoryCertificateStorage Storage { get; } = new();
    public CertificateEventCapture Events { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<CertificateDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<ICertificateMetadataProvider>(Metadata);
            services.AddSingleton<ICertificateRequiredQuizzes>(RequiredQuizzes);
            services.AddSingleton<ICertificatePdfGenerator>(new InMemoryCertificatePdfGenerator());
            services.AddSingleton<ICertificateStorage>(Storage);

            services.AddScoped<ICertificateRepository, CertificateRepository>();
            services.AddScoped<CertificatesManager>();
            services.AddScoped<ICertificatesApi>(provider => provider.GetRequiredService<CertificatesManager>());

            services.AddMediatR(configuration =>
                configuration.RegisterServicesFromAssembly(typeof(CertificateDbContext).Assembly));

            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<CertificateIssued>, CertificateIssuedCapture>();

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(CertificatesManager).Assembly);
        });
    }

    public IServiceScope CreateScope() => Services.CreateScope();

    public HttpClient ClientFor(Guid userId)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", userId.ToString());
        return client;
    }

    public async Task PublishCourseCompletedAsync(
        Guid userId,
        Guid courseId,
        decimal progressPercent = 100m)
    {
        using var scope = CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new CourseCompleted(userId, courseId, progressPercent, Clock.UtcNow),
            CancellationToken.None);
    }

    public async Task<Certificate?> FindCertificateAsync(Guid userId, Guid courseId)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICertificateRepository>();
        return await repository.FindByUserAndCourseAsync(userId, courseId, CancellationToken.None);
    }

    public async Task<IReadOnlyList<Certificate>> GetCertificatesAsync(Guid userId)
    {
        using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICertificateRepository>();
        return await repository.GetByUserAsync(userId, CancellationToken.None);
    }
}

public sealed class TestClock(DateTimeOffset initial) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = initial;
}

public sealed class StubMetadataProvider : ICertificateMetadataProvider
{
    private readonly Dictionary<(Guid UserId, Guid CourseId), CertificateMetadata> _overrides = new();

    public void Set(
        Guid userId,
        Guid courseId,
        string studentName,
        string courseTitle,
        string instructorName)
        => _overrides[(userId, courseId)] = new CertificateMetadata(studentName, courseTitle, instructorName);

    public Task<Result<CertificateMetadata>> GetAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var metadata = _overrides.TryGetValue((userId, courseId), out var overrideValue)
            ? overrideValue
            : new CertificateMetadata("Student", "Course", "Instructor");

        return Task.FromResult(Result<CertificateMetadata>.Success(metadata));
    }
}

public sealed class StubRequiredQuizzes : ICertificateRequiredQuizzes
{
    public bool Allow { get; set; } = true;
    public Error? Failure { get; set; }
    public List<(Guid UserId, Guid CourseId, DateTimeOffset CompletedAt)> Calls { get; } = [];

    public Task<Result> EnsureRequiredQuizzesPassedAsync(
        Guid userId,
        Guid courseId,
        DateTimeOffset completedAt,
        CancellationToken cancellationToken = default)
    {
        Calls.Add((userId, courseId, completedAt));

        var result = Allow
            ? Result.Success()
            : Result.Failure(Failure ?? new Error("quizzes_required", "Required quizzes are not passed.", ErrorType.Validation));

        return Task.FromResult(result);
    }
}

public sealed class CertificateEventCapture
{
    public List<CertificateIssued> CertificateIssued { get; } = [];
}

public sealed class CertificateIssuedCapture(CertificateEventCapture capture) : INotificationHandler<CertificateIssued>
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