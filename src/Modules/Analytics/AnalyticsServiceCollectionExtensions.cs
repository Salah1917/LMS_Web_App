using Lms.Modules.Analytics.Data;
using Lms.Modules.Analytics.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Analytics;

/// <summary>
/// Registers Analytics persistence, caching/profile seams, the public facade,
/// MediatR event handlers and the in-memory seam defaults.
/// </summary>
public static class AnalyticsServiceCollectionExtensions
{
    public static IServiceCollection AddAnalyticsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<AnalyticsDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(AnalyticsDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "analytics");
        }));

        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<ICacheProvider, InMemoryCacheProvider>();
        services.AddSingleton<IStudentProfileProvider, InMemoryStudentProfileProvider>();
        services.AddSingleton<IPlatformStatsProvider, DefaultPlatformStatsProvider>();
        services.AddSingleton<ICsvExportService, CsvExportService>();

        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<AnalyticsManager>();
        services.AddScoped<IAnalyticsApi>(provider => provider.GetRequiredService<AnalyticsManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(AnalyticsDbContext).Assembly));

        return services;
    }
}
