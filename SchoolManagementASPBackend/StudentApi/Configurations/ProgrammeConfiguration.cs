using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class ProgrammeConfiguration : IEntityTypeConfiguration<Programme>
    {
        public void Configure(EntityTypeBuilder<Programme> builder)
        {
            builder.HasKey(p => p.Id);

            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(p => p.StudyType)
                .IsRequired();

            builder.Property(p => p.DegreeType)
                .IsRequired();

            builder.Property(p => p.Code)
                .IsRequired()
                .HasMaxLength(10);

            builder.HasIndex(p => p.Code)
                .IsUnique();

            builder.Property(p => p.DurationInYears)
                .IsRequired();


            builder.Property(p => p.RequiredCreditUnits)
                .IsRequired()
                .HasDefaultValue(0);


            builder.HasOne(p => p.Department)
                .WithMany(d => d.Programmes)
                .HasForeignKey(p => p.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(p => p.Students)
                .WithOne(s => s.Programme)
                .HasForeignKey(s => s.ProgrammeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
