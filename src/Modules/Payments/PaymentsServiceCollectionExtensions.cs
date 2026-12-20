using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Payments;

/// <summary>
/// Registers Payments persistence, cross-module seams, the public facade,
/// MediatR handlers and the configurable platform-fee / grace policies.
/// </summary>
public static class PaymentsServiceCollectionExtensions
{
    public static IServiceCollection AddPaymentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<PaymentsDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(PaymentsDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "payments");
        }));

        services.Configure<PaymentsOptions>(configuration.GetSection(PaymentsOptions.SectionName));
        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<ICourseCatalog, InMemoryCourseCatalog>();
        services.AddSingleton<IEnrollmentChecker, StubEnrollmentChecker>();
        services.AddSingleton<IPaymentGateway, StubPaymentGateway>();
        services.AddSingleton<ICouponValidator, StubCouponValidator>();
        services.AddSingleton<IWebhookSignatureVerifier, StubWebhookSignatureVerifier>();
        services.AddSingleton<IWebhookEventStore, InMemoryWebhookEventStore>();
        services.AddSingleton<IRefundProcessor, RefundProcessor>();

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<PaymentsManager>();
        services.AddScoped<IPaymentsApi>(provider => provider.GetRequiredService<PaymentsManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(PaymentsDbContext).Assembly));

        return services;
    }
}
