using Lms.Modules.Certificates.Data;
using Lms.Modules.Certificates.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Certificates;

/// <summary>
/// Registers Certificates persistence, cross-module seams, the public facade,
/// MediatR handlers and the in-memory PDF/storage defaults.
/// </summary>
public static class CertificatesServiceCollectionExtensions
{
    public static IServiceCollection AddCertificatesModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<CertificateDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(CertificateDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "certificates");
        }));

        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<ICertificateMetadataProvider, InMemoryCertificateMetadataProvider>();
        services.AddSingleton<ICertificateRequiredQuizzes, NoOpCertificateRequiredQuizzes>();
        services.AddSingleton<ICertificatePdfGenerator, InMemoryCertificatePdfGenerator>();
        services.AddSingleton<ICertificateStorage, InMemoryCertificateStorage>();

        services.AddScoped<ICertificateRepository, CertificateRepository>();
        services.AddScoped<CertificatesManager>();
        services.AddScoped<ICertificatesApi>(provider => provider.GetRequiredService<CertificatesManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(CertificateDbContext).Assembly));

        return services;
    }
}