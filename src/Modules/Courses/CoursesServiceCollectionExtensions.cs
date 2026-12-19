using Lms.Modules.Courses.Data;
using Lms.Modules.Courses.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Modules.Courses;

/// <summary>
/// Registers Courses persistence, repository, the application facade (ICoursesApi), and MediatR notifications.
/// <c>Lms.Api</c> calls this from its composition root.
/// </summary>
public static class CoursesServiceCollectionExtensions
{
    public static IServiceCollection AddCoursesModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<CoursesDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<ICoursesRepository, CoursesRepository>();
        services.AddScoped<CoursesManager>();
        services.AddScoped<ICoursesApi>(provider => provider.GetRequiredService<CoursesManager>());
        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(CoursesDbContext).Assembly));

        return services;
    }
}