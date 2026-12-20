using Lms.Modules.Users.Data;
using Lms.Modules.Users.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Caching.Memory;

namespace Lms.Modules.Users;

public static class UsersServiceCollectionExtensions
{
    public static IServiceCollection AddUsersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<UsersDbContext>(options => options.UseSqlServer(connectionString));
        services.AddMemoryCache();
        services.AddSingleton<InstructorProfileCache>();
        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddScoped<UsersManager>();
        services.AddScoped<Lms.Modules.Users.IUsersApi>(provider => provider.GetRequiredService<UsersManager>());
        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(UsersDbContext).Assembly));

        return services;
    }
}