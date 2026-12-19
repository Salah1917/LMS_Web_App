using Lms.Modules.Enrollment.Data;
using Lms.Modules.Enrollment.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Enrollment;

/// <summary>
/// Registers Enrollment persistence, cross-module seams, the public facade,
/// MediatR handlers and the configurable refund/access policies.
/// </summary>
public static class EnrollmentServiceCollectionExtensions
{
    public static IServiceCollection AddEnrollmentModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<EnrollmentDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(EnrollmentDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "enrollment");
        }));

        services.Configure<EnrollmentOptions>(configuration.GetSection(EnrollmentOptions.SectionName));
        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<ICourseCatalog, InMemoryCourseCatalog>();
        services.AddSingleton<ISubscriptionAccess, InMemorySubscriptionAccess>();
        services.AddSingleton<IUserRoleProvider, InMemoryUserRoleProvider>();
        services.AddSingleton<IProgressLookup, InMemoryProgressLookup>();
        services.AddSingleton<IPaymentRefunder, StubPaymentRefunder>();
        services.AddSingleton<IAccessCache, InMemoryAccessCache>();

        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<EnrollmentManager>();
        services.AddScoped<ICourseAccessService>(provider => provider.GetRequiredService<EnrollmentManager>());
        services.AddScoped<IEnrollmentApi>(provider => provider.GetRequiredService<EnrollmentManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(EnrollmentDbContext).Assembly));

        return services;
    }
}
