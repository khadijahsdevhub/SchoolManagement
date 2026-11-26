using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Curricula;

public class CurriculumPlacementCourseRequest
{
    [Range(1, int.MaxValue)]
    public int CourseId { get; init; }

    [Required]
    [RegularExpression("^(Compulsory|Elective)$")]
    public string Classification { get; init; } = string.Empty;
}

public sealed class CurriculumPlacementRequest : CurriculumPlacementCourseRequest
{
    public int? Level { get; init; }

    public int? StudyYear { get; init; }

    [Range(1, 2)]
    public int SemesterPosition { get; init; }

}
