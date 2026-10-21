using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class CourseConfiguration : IEntityTypeConfiguration<Course>
    {
        public void Configure(EntityTypeBuilder<Course> builder)
        {
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.Code)
                .IsRequired()
                .HasMaxLength(10);

            builder.HasIndex(c => c.Code)
                .IsUnique();

            builder.Property(c => c.CreditUnits)
                .IsRequired();

            builder.Property(c => c.DepartmentId)
                .IsRequired();

            builder.HasMany(c => c.CourseOfferings)
                .WithOne(co => co.Course)
                .HasForeignKey(co => co.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Department)
                .WithMany(d => d.Courses)
                .HasForeignKey(c => c.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
