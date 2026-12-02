using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;


namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class StudentConfiguration : IEntityTypeConfiguration<Student>
    {
        public void Configure(EntityTypeBuilder<Student> builder)
        {
            builder.HasKey(s => s.Id);

            builder.Property(s => s.MatricNumber)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(s => s.Level)
                .IsRequired()
                .HasDefaultValue(100);
        
            builder.Property(s => s.AdmissionYear)
                .IsRequired();

            builder.Property(s => s.ProgrammeId)
                .IsRequired();

            builder.Property(s => s.UserId)
                .IsRequired();

            builder.HasIndex(s => s.MatricNumber)
                .IsUnique();

            builder.HasIndex(s => s.UserId)
                .IsUnique();

            builder.HasOne(s => s.User)
                .WithOne(u => u.Student)
                .HasForeignKey<Student>(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.Programme)
                .WithMany(p => p.Students)
                .HasForeignKey(s => s.ProgrammeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(s => s.Attendances)
                .WithOne(a => a.Student)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);


            builder.HasMany(s => s.Enrollments)
                .WithOne(e => e.Student)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
