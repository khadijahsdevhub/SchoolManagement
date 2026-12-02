using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class ClassSessionConfiguration : IEntityTypeConfiguration<ClassSession>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<ClassSession> builder)
        {
            builder.HasKey(cs => cs.Id);


            builder.Property(cs => cs.CourseOfferingId)
                .IsRequired();

            builder.Property(cs => cs.Topic)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(cs => cs.Description)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(cs => cs.StartTime)
                .IsRequired();

            builder.Property(cs => cs.EndTime)
                .IsRequired();

            builder.HasOne(cs => cs.CourseOffering)
                .WithMany(co => co.ClassSessions)
                .HasForeignKey(cs => cs.CourseOfferingId)
                .OnDelete(DeleteBehavior.Restrict);


            builder.HasMany(cs => cs.Attendances)
                .WithOne(a => a.ClassSession)
                .HasForeignKey(a => a.ClassSessionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    
    }
}
