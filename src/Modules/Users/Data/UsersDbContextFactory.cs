using Lms.Modules.Users.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Modules.Users.Data;

public sealed class UsersDbContextFactory : IDesignTimeDbContextFactory<UsersDbContext>
{
    public UsersDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<UsersDbContext>()
            .UseSqlServer("Server=localhost;Database=LmsUsersDesign;TrustServerCertificate=True;")
            .Options;

        return new UsersDbContext(options);
    }
}