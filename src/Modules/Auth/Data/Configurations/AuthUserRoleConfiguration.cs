using Lms.Modules.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lms.Modules.Auth.Data.Configurations;

public sealed class AuthUserRoleConfiguration : IEntityTypeConfiguration<AuthUserRole>
{
    public void Configure(EntityTypeBuilder<AuthUserRole> builder)
    {
        builder.ToTable("user_roles");
        builder.HasKey(role => new { role.UserId, role.Role });
        builder.Property(role => role.UserId).HasColumnName("user_id");
        builder.Property(role => role.Role)
            .HasColumnName("role")
            .HasMaxLength(20)
            .IsRequired();
        builder.HasIndex(role => role.Role);
    }
}