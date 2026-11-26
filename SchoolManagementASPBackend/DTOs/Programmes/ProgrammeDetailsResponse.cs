namespace SchoolManagementASPBackend.DTOs.Programmes;

public sealed class ProgrammeDetailsResponse : ProgrammeResponse
{
    public int FacultyId { get; init; }
    public string FacultyName { get; init; } = string.Empty;
    public int StudentCount => StudentCountsByLevel.Sum(bucket => bucket.StudentCount);
    public IReadOnlyList<ProgrammeStudentLevelCount> StudentCountsByLevel { get; set; } = [];
}

public sealed record ProgrammeStudentLevelCount(int Level, int StudentCount);
