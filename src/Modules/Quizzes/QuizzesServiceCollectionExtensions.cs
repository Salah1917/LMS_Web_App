using Lms.Modules.Quizzes.Data;
using Lms.Modules.Quizzes.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Modules.Quizzes;

public static class QuizzesServiceCollectionExtensions
{
    public static IServiceCollection AddQuizzesModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=LmsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        services.AddDbContext<QuizzesDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(QuizzesDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "quizzes");
        }));

        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton<IQuizLessonAccess, DenyAllQuizLessonAccess>();
        services.TryAddSingleton<IQuizLessonCompletion, NoOpQuizLessonCompletion>();

        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<QuizzesManager>();
        services.AddScoped<IQuizzesApi>(provider => provider.GetRequiredService<QuizzesManager>());
        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(QuizzesDbContext).Assembly));

        return services;
    }
}
