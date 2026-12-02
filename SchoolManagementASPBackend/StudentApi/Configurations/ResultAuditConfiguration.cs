
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class ResultAuditConfiguration
        : IEntityTypeConfiguration<ResultAudit>
    {
        public void Configure(EntityTypeBuilder<ResultAudit> builder)
        {
            builder.HasKey(a => a.Id);

            builder.Property(a => a.Action)
                .IsRequired()
                .HasMaxLength(40);

            builder.Property(a => a.PreviousStatus)
                .HasMaxLength(20);

            builder.Property(a => a.NewStatus)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(a => a.Reason)
                .HasMaxLength(500);

            builder.Property(a => a.PreviousScore)
                .HasColumnType("decimal(5,2)");

            builder.Property(a => a.NewScore)
                .HasColumnType("decimal(5,2)");

            builder.HasOne(a => a.Result)
                .WithMany()
                .HasForeignKey(a => a.ResultId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(a => a.ActorUser)
                .WithMany()
                .HasForeignKey(a => a.ActorUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(a => new
            {
                a.ResultId,
                a.CreatedAtUtc
            });
        }
    }
}
