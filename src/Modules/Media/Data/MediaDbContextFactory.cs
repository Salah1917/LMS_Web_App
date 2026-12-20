using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Media.Data;

/// <summary>
/// Design-time factory for <see cref="MediaDbContext"/> used by EF Core tools.
/// </summary>
public sealed class MediaDbContextFactory : IDesignTimeDbContextFactory<MediaDbContext>
{
    public MediaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MEDIA_DB_CONNECTION")
            ?? "Server=localhost;Database=Lms_Media;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<MediaDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(MediaDbContext).Assembly.FullName);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "media");
        });

        return new MediaDbContext(optionsBuilder.Options);
    }
}
