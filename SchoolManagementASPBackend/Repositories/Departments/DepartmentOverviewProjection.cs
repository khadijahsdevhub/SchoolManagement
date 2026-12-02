namespace SchoolManagementASPBackend.Repositories.Departments;

public sealed record DepartmentOverviewProjection(
    int Id, string Name, List<DepartmentOverviewCounts> Departments);

public sealed record DepartmentOverviewCounts(
    int Id, string Name, int ProgrammeCount, int StudentCount, int TeacherCount);
