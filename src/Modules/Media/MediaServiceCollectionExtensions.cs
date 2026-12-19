using Lms.Modules.Media.Data;
using Lms.Modules.Media.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Media;

/// <summary>
/// Registers Media persistence, storage/transcoding abstractions, the application
/// facade and background transcoding. <c>Lms.Api</c> calls this from its composition root.
/// </summary>
public static class MediaServiceCollectionExtensions
{
    public static IServiceCollection AddMediaModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<MediaDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(MediaDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "media");
        }));

        services.Configure<MediaOptions>(configuration.GetSection(MediaOptions.SectionName));
        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<IObjectStorage, InMemoryObjectStorage>();
        services.AddSingleton<IFileValidator, FileValidator>();
        services.AddSingleton<IHlsTranscoder, StubHlsTranscoder>();
        services.AddSingleton<IImageProcessor, StubImageProcessor>();
        services.AddSingleton<ILessonAccessGuard, InMemoryLessonAccessGuard>();
        services.AddSingleton<ITranscodingQueue, InMemoryTranscodingQueue>();

        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<ITranscodingJobProcessor, TranscodingJobProcessor>();
        services.AddScoped<MediaManager>();
        services.AddScoped<IMediaApi>(provider => provider.GetRequiredService<MediaManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(MediaDbContext).Assembly));
        services.AddHostedService<TranscodingWorker>();

        return services;
    }
}
