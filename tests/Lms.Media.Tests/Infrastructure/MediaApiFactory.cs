using System.Security.Claims;
using System.Text.Encodings.Web;
using Lms.Modules.Media;
using Lms.Modules.Media.Data;
using Lms.Modules.Media.Domain;
using Lms.Modules.Media.Services;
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

namespace Lms.Media.Tests.Infrastructure;

/// <summary>
/// Boots Lms.Api in the Testing environment with an in-memory Media database
/// and a header-based auth scheme, so no Auth/Enrollment module is required.
/// </summary>
public sealed class MediaApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LmsMediaTests_{Guid.NewGuid():N}";

    public TestClock Clock { get; } = new();
    public MediaEventCapture Events { get; } = new();
    public InMemoryLessonAccessGuard AccessGuard { get; } = new() { AllowAllInstructors = false };
    public StubHlsTranscoder Transcoder { get; } = new();
    public StubImageProcessor ImageProcessor { get; } = new();
    public InMemoryObjectStorage Storage { get; }

    public MediaApiFactory() => Storage = new InMemoryObjectStorage(Clock);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<MediaDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<IObjectStorage>(Storage);
            services.AddSingleton<IFileValidator, FileValidator>();
            services.AddSingleton<IHlsTranscoder>(Transcoder);
            services.AddSingleton<IImageProcessor>(ImageProcessor);
            services.AddSingleton<ILessonAccessGuard>(AccessGuard);
            services.AddSingleton<ITranscodingQueue, InMemoryTranscodingQueue>();

            services.AddScoped<IMediaRepository, MediaRepository>();
            services.AddScoped<ITranscodingJobProcessor, TranscodingJobProcessor>();
            services.AddScoped<MediaManager>();
            services.AddScoped<IMediaApi>(provider => provider.GetRequiredService<MediaManager>());

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(MediaDbContext).Assembly));
            services.AddSingleton(Events);
            services.AddScoped<INotificationHandler<VideoProcessed>, VideoProcessedCapture>();
            services.AddScoped<INotificationHandler<VideoProcessingFailed>, VideoProcessingFailedCapture>();

            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.AddAuthorization();
            services.AddControllers().AddApplicationPart(typeof(MediaManager).Assembly);
        });
    }

    public async Task ProcessTranscodingAsync(Guid lessonId)
    {
        using var scope = Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<ITranscodingJobProcessor>();
        await processor.ProcessAsync(lessonId);
    }
}

public sealed class TestClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class MediaEventCapture
{
    public List<VideoProcessed> Processed { get; } = [];
    public List<VideoProcessingFailed> Failed { get; } = [];
}

public sealed class VideoProcessedCapture(MediaEventCapture capture) : INotificationHandler<VideoProcessed>
{
    public Task Handle(VideoProcessed notification, CancellationToken cancellationToken)
    {
        capture.Processed.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class VideoProcessingFailedCapture(MediaEventCapture capture) : INotificationHandler<VideoProcessingFailed>
{
    public Task Handle(VideoProcessingFailed notification, CancellationToken cancellationToken)
    {
        capture.Failed.Add(notification);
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
