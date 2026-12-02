using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations;

public sealed class CurriculumStudySlotConfiguration : IEntityTypeConfiguration<CurriculumStudySlot>
{
    public void Configure(EntityTypeBuilder<CurriculumStudySlot> builder)
    {
        builder.HasKey(slot => new { slot.CurriculumId, slot.StudyYear, slot.SemesterPosition });
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_CurriculumStudySlots_ValidSlot", "[StudyYear] > 0 AND [SemesterPosition] IN (1, 2)"));
    }
}
