using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations;

public sealed class CurriculumCourseConfiguration : IEntityTypeConfiguration<CurriculumCourse>
{
    public void Configure(EntityTypeBuilder<CurriculumCourse> builder)
    {
        builder.HasOne(placement => placement.Curriculum)
            .WithMany(curriculum => curriculum.Courses)
            .HasForeignKey(placement => placement.CurriculumId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(placement => placement.Course)
            .WithMany()
            .HasForeignKey(placement => placement.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(placement => new { placement.CurriculumId, placement.CourseId }).IsUnique();
        builder.Property(placement => placement.Classification).IsRequired().HasMaxLength(10);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_CurriculumCourses_SemesterPosition", "[SemesterPosition] IN (1, 2)");
            table.HasCheckConstraint("CK_CurriculumCourses_Classification", "[Classification] IN ('Compulsory', 'Elective')");
            table.HasCheckConstraint("CK_CurriculumCourses_LevelOrStudyYear",
                "([Level] IS NOT NULL AND [Level] IN (100, 200, 300, 400, 500, 600) AND [StudyYear] IS NULL) OR " +
                "([Level] IS NULL AND [StudyYear] IS NOT NULL AND [StudyYear] > 0)");
        });
    }
}
