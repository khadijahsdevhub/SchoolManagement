namespace SchoolManagementASPBackend.DTOs.Faculties
{
    public sealed class FacultyDetailsResponse : FacultyResponse
    {
        public int DepartmentCount => Departments.Count;
        public int ProgrammeCount => Departments.Sum(department => department.ProgrammeCount);
        public int StudentCount => Departments.Sum(department => department.StudentCount);
        public int TeacherCount => Departments.Sum(department => department.TeacherCount);
        public List<FacultyDepartmentResponse> Departments { get; init; } = [];
    }

    public sealed class FacultyDepartmentResponse
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Code { get; init; } = string.Empty;
        public int ProgrammeCount { get; init; }
        public int StudentCount { get; init; }
        public int TeacherCount { get; init; }
    }
}
