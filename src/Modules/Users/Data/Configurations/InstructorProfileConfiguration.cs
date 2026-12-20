using Lms.Modules.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lms.Modules.Users.Data.Configurations;

public sealed class InstructorProfileConfiguration : IEntityTypeConfiguration<InstructorProfile>
{
    public void Configure(EntityTypeBuilder<InstructorProfile> builder)
    {
        builder.ToTable("instructor_profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasColumnName("user_id").ValueGeneratedNever();
        builder.Ignore(profile => profile.UserId);

        builder.Property(profile => profile.CourseCount)
            .HasColumnName("course_count")
            .IsRequired()
            .HasDefaultValue(0);
        builder.Property(profile => profile.StudentCount)
            .HasColumnName("student_count")
            .IsRequired()
            .HasDefaultValue(0);
        builder.Property(profile => profile.AverageRating)
            .HasColumnName("avg_rating")
            .HasPrecision(4, 2)
            .IsRequired()
            .HasDefaultValue(0m);
        builder.Property(profile => profile.UpdatedAt).HasColumnName("updated_at");
    }
}