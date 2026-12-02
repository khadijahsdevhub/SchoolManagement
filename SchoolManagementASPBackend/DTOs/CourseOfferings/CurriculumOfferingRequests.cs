namespace SchoolManagementASPBackend.DTOs.CourseOfferings;

public class CurriculumOfferingSlotRequest
{
    public int ProgrammeId { get; set; }
    public int SemesterId { get; set; }
    public int SemesterPosition { get; set; }
    public int? Level { get; set; }
    public int? StudyYear { get; set; }
}

public sealed class BulkCourseOfferingRequest : CurriculumOfferingSlotRequest
{
    public List<BulkCourseOfferingItem?>? Courses { get; set; }
}

public sealed record BulkCourseOfferingItem(int CourseId, int TeacherId);

public sealed record CurriculumOfferingCourse(
    int CourseId, string Code, string Name, int CreditUnits, int DepartmentId, string DepartmentName,
    string Classification, int? OfferingId, int? TeacherId, string? TeacherName);

public sealed record CurriculumOfferingSlotResponse(
    int ProgrammeId, int SemesterId, int AcademicSessionId, int SemesterPosition,
    int? Level, int? StudyYear, bool IsConfigured, IReadOnlyList<CurriculumOfferingCourse> Courses);
