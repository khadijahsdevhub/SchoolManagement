using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
    {
        public void Configure(EntityTypeBuilder<Teacher> builder)
        {
            builder.HasKey(t => t.Id);

            builder.Property(t => t.UserId)
                .IsRequired();

            builder.Property(t => t.DepartmentId)
                .IsRequired();

            builder.HasOne(t => t.Department)
                .WithMany(d => d.Teachers)
                .HasForeignKey(t => t.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.User)
                .WithOne(u => u.Teacher) 
                .HasForeignKey<Teacher>(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(t => t.CourseOfferings)
                .WithOne(co => co.Teacher)
                .HasForeignKey(co => co.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(t => t.UserId)
                .IsUnique();
        }
    }
}
