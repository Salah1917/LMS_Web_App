using Lms.Modules.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

namespace Lms.Modules.Users.Data.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(profile => profile.Email)
            .HasColumnName("email")
            .HasMaxLength(320)
            .IsRequired();
        builder.HasIndex(profile => profile.Email).IsUnique();

        builder.Property(profile => profile.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(profile => profile.Phone)
            .HasColumnName("phone")
            .HasMaxLength(32);
        builder.Property(profile => profile.AvatarUrl)
            .HasColumnName("avatar_url")
            .HasMaxLength(2048);
        builder.Property(profile => profile.Bio)
            .HasColumnName("bio")
            .HasMaxLength(1000);
        builder.Property(profile => profile.Headline)
            .HasColumnName("headline")
            .HasMaxLength(200);

        builder.Property(profile => profile.SocialLinks)
            .HasColumnName("social_links")
            .HasColumnType("nvarchar(max)")
            .HasConversion(new ValueConverter<Dictionary<string, string>, string>(
                value => JsonSerializer.Serialize(value, JsonSerializerOptions.Web),
                value => JsonSerializer.Deserialize<Dictionary<string, string>>(value, JsonSerializerOptions.Web) ?? new()))
            .IsRequired();

        builder.Property(profile => profile.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(profile => profile.CreatedAt).HasColumnName("created_at");
        builder.Property(profile => profile.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(profile => profile.Roles)
            .WithOne(role => role.User)
            .HasForeignKey(role => role.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}