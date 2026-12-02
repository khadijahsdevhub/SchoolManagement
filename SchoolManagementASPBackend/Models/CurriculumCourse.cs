namespace SchoolManagementASPBackend.Models;

public sealed class CurriculumCourse
{
    public int Id { get; set; }
    public int CurriculumId { get; set; }
    public Curriculum Curriculum { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int? Level { get; set; }
    public int? StudyYear { get; set; }
    public int SemesterPosition { get; set; }
    public string Classification { get; set; } = string.Empty;
}
