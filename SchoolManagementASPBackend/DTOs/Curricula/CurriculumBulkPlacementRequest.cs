using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Curricula;

public sealed class CurriculumBulkPlacementRequest
{
    public int? Level { get; init; }
    public int? StudyYear { get; init; }

    [Range(1, 2)]
    public int SemesterPosition { get; init; }

    [Required]
    [MinLength(1)]
    public List<CurriculumPlacementCourseRequest?> Courses { get; init; } = [];
}
