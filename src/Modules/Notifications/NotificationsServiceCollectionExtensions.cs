using Lms.Modules.Notifications.Data;
using Lms.Modules.Notifications.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Notifications;

/// <summary>
/// Registers Notifications persistence, sender/queue seams, the public facade,
/// MediatR handlers and the in-memory delivery defaults.
/// </summary>
public static class NotificationsServiceCollectionExtensions
{
    public static IServiceCollection AddNotificationsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<NotificationDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(NotificationDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "notifications");
        }));

        services.TryAddSingleton<IClock, SystemClock>();

        services.AddSingleton<IEmailSender, InMemoryEmailSender>();
        services.AddSingleton<INotificationQueue, InMemoryNotificationQueue>();
        services.AddSingleton<INotificationDeliveryLog, InMemoryNotificationDeliveryLog>();
        services.AddSingleton<IUserEmailProvider, InMemoryUserEmailProvider>();

        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<NotificationsManager>();
        services.AddScoped<INotificationsApi>(provider => provider.GetRequiredService<NotificationsManager>());

        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(NotificationDbContext).Assembly));

        return services;
    }
}
