using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
    {
        public void Configure(EntityTypeBuilder<CourseOffering> builder)
        {
            builder.HasKey(co => co.Id);

            builder.Property(co => co.CourseId)
                .IsRequired();

            builder.Property(co => co.TeacherId)
                .IsRequired();

            builder.Property(co => co.SemesterId)
                .IsRequired();

            builder.Property(co => co.Year)
                .IsRequired();

            builder.HasOne(co => co.Course)
                .WithMany(c => c.CourseOfferings)
                .HasForeignKey(co => co.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(co => co.Teacher)
                .WithMany(t => t.CourseOfferings)
                .HasForeignKey(co => co.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(co => co.Semester)
                .WithMany(s => s.CourseOfferings)
                .HasForeignKey(co => co.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(co => co.Enrollments)
                .WithOne(e => e.CourseOffering)
                .HasForeignKey(e => e.CourseOfferingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(co => co.ClassSessions)
                .WithOne(cs => cs.CourseOffering)
                .HasForeignKey(cs => cs.CourseOfferingId)
                .OnDelete(DeleteBehavior.Restrict);

            //builder.HasIndex(co => new { co.CourseId, co.SemesterId, co.Year })
            //    .IsUnique();
        }
    
    }
}
