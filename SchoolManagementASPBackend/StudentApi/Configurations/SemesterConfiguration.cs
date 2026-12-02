using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class SemesterConfiguration : IEntityTypeConfiguration<Semester>
    {
        public void Configure(EntityTypeBuilder<Semester> builder)
        {
            builder.HasKey(s => s.Id);
            builder.ToTable(table => table.HasCheckConstraint("CK_Semesters_SemesterPosition",
                "[SemesterPosition] IS NULL OR [SemesterPosition] IN (1, 2)"));

            builder.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(s => s.StartDate)
                .IsRequired();

            builder.Property(s => s.EndDate)
                .IsRequired();


            builder.Property(s => s.EnrollmentStartDate)
                .IsRequired();

            builder.Property(s => s.EnrollmentEndDate)
                .IsRequired();

            builder.HasIndex(s => new { s.AcademicSessionId, s.Name })
                .IsUnique();

            builder.HasMany(s => s.CourseOfferings)
                .WithOne(co => co.Semester)
                .HasForeignKey(co => co.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
