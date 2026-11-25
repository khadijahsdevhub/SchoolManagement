namespace SchoolManagementASPBackend.DTOs.Departments;

public sealed class DepartmentDetailsResponse : DepartmentResponse
{
    public int ProgrammeCount => Programmes.Count;
    public int CourseCount { get; init; }
    public int StudentCount => Programmes.Sum(programme => programme.StudentCount);
    public int TeacherCount { get; init; }
    public List<DepartmentProgrammeResponse> Programmes { get; init; } = [];
}

public sealed class DepartmentProgrammeResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string StudyType { get; init; } = string.Empty;
    public string DegreeType { get; init; } = string.Empty;
    public int DurationInYears { get; init; }
    public int RequiredCreditUnits { get; init; }
    public int StudentCount { get; init; }
}
