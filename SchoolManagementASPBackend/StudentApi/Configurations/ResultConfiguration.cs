using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class ResultConfiguration
        : IEntityTypeConfiguration<Result>
    {
        public void Configure(EntityTypeBuilder<Result> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.EnrollmentId)
                .IsRequired();

            builder.Property(r => r.Score)
                .IsRequired()
                .HasColumnType("decimal(5,2)");

            builder.Property(r => r.Grade)
                .IsRequired()
                .HasMaxLength(1);

            builder.Property(r => r.GradePoint)
                .IsRequired();

            builder.Property(r => r.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("Draft");

            builder.Property(r => r.RejectionReason)
                .HasMaxLength(500);

            // One result per enrollment
            builder.HasIndex(r => r.EnrollmentId)
                .IsUnique();

            // Result -> Enrollment
            builder.HasOne(r => r.Enrollment)
                .WithOne(e => e.Result)
                .HasForeignKey<Result>(r => r.EnrollmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Result -> Reviewing Admin
            builder.HasOne(r => r.ReviewedByUser)
                .WithMany()
                .HasForeignKey(r => r.ReviewedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Database-level score validation
            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Results_Score",
                    "[Score] >= 0 AND [Score] <= 100");

                t.HasCheckConstraint(
                    "CK_Results_GradePoint",
                    "[GradePoint] >= 0 AND [GradePoint] <= 5");

                t.HasCheckConstraint(
                    "CK_Results_Status",
                    "[Status] IN ('Draft', 'Submitted', 'Published', 'Rejected')");
            });


            builder.Property(r => r.RowVersion)
                .IsRowVersion();

        }
    }
}