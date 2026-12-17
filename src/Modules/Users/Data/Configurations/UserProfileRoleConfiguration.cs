using Lms.Modules.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lms.Modules.Users.Data.Configurations;

public sealed class UserProfileRoleConfiguration : IEntityTypeConfiguration<UserProfileRole>
{
    public void Configure(EntityTypeBuilder<UserProfileRole> builder)
    {
        builder.ToTable("user_roles");
        builder.HasKey(role => new { role.UserId, role.Role });
        builder.Property(role => role.UserId).HasColumnName("user_id");
        builder.Property(role => role.Role).HasColumnName("role").HasMaxLength(32).IsRequired();

        builder.HasOne(role => role.User)
            .WithMany(profile => profile.Roles)
            .HasForeignKey(role => role.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}