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
            ?? "Server=localhost,1433;Database=LmsDb;User Id=sa;Password=Lms_Change_Me_123;TrustServerCertificate=True;";

        services.AddDbContext<CoursesDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<ICoursesRepository, CoursesRepository>();
        services.AddScoped<CoursesManager>();
        services.AddScoped<ICoursesApi>(provider => provider.GetRequiredService<CoursesManager>());
        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(CoursesDbContext).Assembly));

        return services;
    }
}