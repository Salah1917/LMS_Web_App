using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Auth.Data;

/// <summary>
/// Design-time factory so migrations can be generated without a running API or
/// a live SQL Server instance.
/// </summary>
public sealed class AuthDbContextFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AuthDbContext>()
            .UseSqlServer(
                "Server=localhost,1433;Database=LmsDesign;User Id=sa;Password=Lms_Change_Me_123;TrustServerCertificate=True;")
            .Options);
}