using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class AcademicSessionConfiguration : IEntityTypeConfiguration<AcademicSession>
    {
        public void Configure(EntityTypeBuilder <AcademicSession> builder)
        {
            builder.Property(a => a.Id)
                .IsRequired();

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Name)
                .IsRequired()
                .HasMaxLength(9);

            builder.HasIndex(a => a.Name)
                .IsUnique();

            builder.Property(a => a.StartDate)
                .IsRequired();

            builder.Property(a => a.EndDate)
                .IsRequired();

            builder.HasMany(a => a.Semesters)
                .WithOne(s => s.AcademicSession )
                .HasForeignKey(s => s.AcademicSessionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
