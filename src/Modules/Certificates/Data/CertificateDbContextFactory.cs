using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Certificates.Data;

/// <summary>Design-time factory for EF Core tooling.</summary>
public sealed class CertificateDbContextFactory : IDesignTimeDbContextFactory<CertificateDbContext>
{
    public CertificateDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("CERTIFICATES_DB_CONNECTION")
            ?? "Server=localhost;Database=Lms_Certificates;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<CertificateDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(CertificateDbContext).Assembly.FullName!);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "certificates");
        });

        return new CertificateDbContext(optionsBuilder.Options);
    }
}