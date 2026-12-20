using Lms.Modules.Progress.Data;
using Lms.Modules.Progress.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Progress;

/// <summary>
/// Registers Progress persistence, cross-module seams, the public facade,
/// MediatR handlers and the periodic position flush.
/// </summary>
public static class ProgressServiceCollectionExtensions
{
    public static IServiceCollection AddProgressModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<ProgressDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(ProgressDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "progress");
        }));

        services.Configure<ProgressOptions>(configuration.GetSection(ProgressOptions.SectionName));
        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<ICourseLessonCatalog, InMemoryCourseLessonCatalog>();
        services.AddSingleton<IEnrollmentAccess, StubEnrollmentAccess>();
        services.AddSingleton<IProgressBuffer, BufferingProgressBuffer>();
        services.AddHostedService<ProgressFlushService>();

        services.AddScoped<IProgressRepository, ProgressRepository>();
        services.AddScoped<ProgressManager>();
        services.AddScoped<IProgressWriter>(provider => provider.GetRequiredService<ProgressManager>());
        services.AddScoped<IProgressApi>(provider => provider.GetRequiredService<ProgressManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(ProgressDbContext).Assembly));

        return services;
    }
}