using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
    {
        public void Configure(EntityTypeBuilder<Attendance> builder)
        {
            builder.Property(a => a.Id)
                .IsRequired();

            builder.HasKey(a => a.Id);
            builder.Property(a => a.RowVersion).IsRowVersion();

            builder.Property(a => a.StudentId)
                .IsRequired();

            builder.Property(a => a.ClassSessionId)
                .IsRequired();

            builder.Property(a => a.Status)
                .IsRequired()
                .HasMaxLength(20);

            builder.HasOne(a => a.Student)
                .WithMany(s => s.Attendances)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(a => a.ClassSession)
                .WithMany(cs => cs.Attendances)
                .HasForeignKey(a => a.ClassSessionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(a => new { a.StudentId, a.ClassSessionId })
                .IsUnique();
        }

    }
}
