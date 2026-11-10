
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class TeacherInvitationConfiguration
        : IEntityTypeConfiguration<TeacherInvitation>
    {
        public void Configure(EntityTypeBuilder<TeacherInvitation> builder)
        {
            builder.HasKey(t => t.Id);

            builder.Property(t => t.Email)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(t => t.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(t => t.ExpiresAtUtc)
                .IsRequired();

            builder.Property(t => t.UsedAtUtc)
                .IsRequired(false);

            builder.Property(t => t.CreatedAtUtc)
                .IsRequired();

            builder.Property(t => t.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.HasOne(t => t.Department)
                .WithMany()
                .HasForeignKey(t => t.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.CreatedBy)
                .WithMany()
                .HasForeignKey(t => t.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(t => t.TokenHash)
                .IsUnique();

            builder.HasIndex(t => t.Email);
        }
    }
}
