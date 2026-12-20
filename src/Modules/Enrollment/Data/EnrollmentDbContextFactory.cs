using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Enrollment.Data;

/// <summary>Design-time factory for EF Core tooling.</summary>
public sealed class EnrollmentDbContextFactory : IDesignTimeDbContextFactory<EnrollmentDbContext>
{
    public EnrollmentDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ENROLLMENT_DB_CONNECTION")
            ?? "Server=localhost;Database=Lms_Enrollment;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<EnrollmentDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(EnrollmentDbContext).Assembly.FullName);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "enrollment");
        });

        return new EnrollmentDbContext(optionsBuilder.Options);
    }
}
