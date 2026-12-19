using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Quizzes.Data;

/// <summary>Design-time factory for EF Core tooling.</summary>
public sealed class QuizzesDbContextFactory : IDesignTimeDbContextFactory<QuizzesDbContext>
{
    public QuizzesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("QUIZZES_DB_CONNECTION")
            ?? "Server=localhost;Database=Lms_Quizzes;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<QuizzesDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(QuizzesDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "quizzes");
        });

        return new QuizzesDbContext(optionsBuilder.Options);
    }
}
