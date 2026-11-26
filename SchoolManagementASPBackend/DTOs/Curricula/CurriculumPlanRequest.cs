using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Curricula;

public sealed class CurriculumPlanRequest
{
    [Required]
    public List<CurriculumPlanSlotRequest?>? Slots { get; init; }
}

public sealed class CurriculumPlanSlotRequest
{
    [Range(1, int.MaxValue)]
    public int StudyYear { get; init; }

    [Range(1, 2)]
    public int SemesterPosition { get; init; }
}
