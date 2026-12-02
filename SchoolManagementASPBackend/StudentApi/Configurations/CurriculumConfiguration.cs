using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations;

public sealed class CurriculumConfiguration : IEntityTypeConfiguration<Curriculum>
{
    public void Configure(EntityTypeBuilder<Curriculum> builder)
    {
        builder.HasOne(curriculum => curriculum.Programme)
            .WithOne()
            .HasForeignKey<Curriculum>(curriculum => curriculum.ProgrammeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(curriculum => curriculum.ProgrammeId).IsUnique();
        builder.HasMany(curriculum => curriculum.StudySlots)
            .WithOne()
            .HasForeignKey(slot => slot.CurriculumId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
