using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class ResultConfiguration : IEntityTypeConfiguration<Result>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Result> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.EnrollmentId)
                .IsRequired();

            builder.Property(r => r.Score)
                .HasPrecision(5, 2)
                .IsRequired();

            builder.Property(r => r.Grade)
                .IsRequired();
                

            builder.Property(r => r.GradePoint)
                .IsRequired();

            builder.HasOne(r => r.Enrollment)
                .WithOne(e => e.Result)
                .HasForeignKey<Result>(r => r.EnrollmentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    
    }
}



