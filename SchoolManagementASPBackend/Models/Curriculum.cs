namespace SchoolManagementASPBackend.Models;

public sealed class Curriculum
{
    public int Id { get; set; }
    public int ProgrammeId { get; set; }
    public Programme Programme { get; set; } = null!;
    public ICollection<CurriculumCourse> Courses { get; set; } = [];
    public ICollection<CurriculumStudySlot> StudySlots { get; set; } = [];
}
