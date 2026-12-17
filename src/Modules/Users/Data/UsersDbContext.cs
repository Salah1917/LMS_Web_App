using Lms.Modules.Users.Data.Configurations;
using Lms.Modules.Users.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Users.Data;

/// <summary>
/// Users module database (<c>users</c> schema). Owns profiles, roles,
/// instructor aggregates and administrative audit entries.
/// </summary>
public sealed class UsersDbContext : DbContext
{
    public UsersDbContext(DbContextOptions<UsersDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserProfile> Profiles => Set<UserProfile>();

    public DbSet<UserProfileRole> ProfileRoles => Set<UserProfileRole>();

    public DbSet<InstructorProfile> InstructorProfiles => Set<InstructorProfile>();

    public DbSet<UserAuditLogEntry> AuditLogEntries => Set<UserAuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("users");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsersDbContext).Assembly);
    }
}