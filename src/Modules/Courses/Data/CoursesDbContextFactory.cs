using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Courses.Data;

/// <summary>
/// Design-time factory for <see cref="CoursesDbContext"/> used by EF Core tools.
/// </summary>
public sealed class CoursesDbContextFactory : IDesignTimeDbContextFactory<CoursesDbContext>
{
    public CoursesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("COURSES_DB_CONNECTION")
            ?? "Server=localhost;Database=Lms_Courses;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<CoursesDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(CoursesDbContext).Assembly.FullName);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "courses");
        });

        return new CoursesDbContext(optionsBuilder.Options);
    }
}