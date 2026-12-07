using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Models;


namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
    {
        public void Configure(EntityTypeBuilder<Enrollment> builder)
        {
            builder.HasKey(e => e.Id);
            builder.ToTable(table => table.HasTrigger("TR_Enrollments_AttendanceEligibility"));

            builder.Property(e => e.StudentId)
                .IsRequired();

            builder.Property(e => e.CourseOfferingId)
                .IsRequired();

            builder.Property(e => e.EnrollmentDate)
                .IsRequired();

            builder.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue(EnrollmentStatuses.Enrolled);

            builder.HasOne(e => e.Student)
                .WithMany(s => s.Enrollments)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.CourseOffering)
                .WithMany(co => co.Enrollments)
                .HasForeignKey(e => e.CourseOfferingId)
                .OnDelete(DeleteBehavior.Restrict);


            builder.HasIndex(e => new { e.StudentId, e.CourseOfferingId })
                .IsUnique();
        }
    
    }
}
