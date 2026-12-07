namespace SchoolManagementASPBackend.DTOs.Overview;

public sealed record StudentOverviewScope(
    int? FacultyId, string? FacultyName, int? DepartmentId, string? DepartmentName,
    int? ProgrammeId, string? ProgrammeName);

public sealed record StudentOverviewTotals(int StudentCount, int ActiveStudentCount, int InactiveStudentCount);
public sealed record StudentOverviewLevel(int Level, int StudentCount);
public sealed record StudentOverviewProgramme(int ProgrammeId, string ProgrammeName, string DegreeType, int StudentCount);
public sealed record StudentOverviewBreakdown(
    IReadOnlyList<StudentOverviewLevel> ByLevel, IReadOnlyList<StudentOverviewProgramme> ByProgramme);
public sealed record StudentOverviewResponse(
    StudentOverviewScope Scope, StudentOverviewTotals Totals, StudentOverviewBreakdown Breakdown);

public sealed record TeacherOverviewScope(int? FacultyId, string? FacultyName, int? DepartmentId, string? DepartmentName);
public sealed record TeacherOverviewTotals(int TeacherCount, int ActiveTeacherCount, int AssignedTeacherCount);
public sealed record TeacherOverviewDepartment(
    int DepartmentId, string DepartmentName, int TeacherCount, int OfferingCount);
public sealed record TeacherOverviewResponse(
    TeacherOverviewScope Scope, TeacherOverviewTotals Totals, IReadOnlyList<TeacherOverviewDepartment> Breakdown,
    string OfferingPeriod);
