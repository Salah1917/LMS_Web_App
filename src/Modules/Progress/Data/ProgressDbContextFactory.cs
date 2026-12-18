using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Progress.Data;

/// <summary>Design-time factory for EF Core tooling.</summary>
public sealed class ProgressDbContextFactory : IDesignTimeDbContextFactory<ProgressDbContext>
{
    public ProgressDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("PROGRESS_DB_CONNECTION")
            ?? "Server=localhost;Database=Lms_Progress;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<ProgressDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(ProgressDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "progress");
        });

        return new ProgressDbContext(optionsBuilder.Options);
    }
}