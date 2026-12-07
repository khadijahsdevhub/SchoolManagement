using SchoolManagementASPBackend.DTOs.Overview;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.Overview;

namespace SchoolManagementASPBackend.Services.Overview;

public sealed class PeopleOverviewService(PeopleOverviewRepository repository)
{
    public async Task<StudentOverviewResponse> GetStudentsAsync(
        int? facultyId, int? departmentId, int? programmeId, CancellationToken ct)
    {
        var (facultyName, departmentName) = await ValidateDepartmentScopeAsync(facultyId, departmentId, ct);
        string? programmeName = null;
        if (programmeId is int selectedProgrammeId)
        {
            var programme = await repository.FindProgrammeAsync(selectedProgrammeId, ct)
                ?? throw new ResourceNotFoundException("Programme not found.");
            if (departmentId.HasValue && programme.DepartmentId != departmentId.Value)
                throw new ArgumentException("The programme does not belong to the selected department.");
            if (facultyId.HasValue && programme.FacultyId != facultyId.Value)
                throw new ArgumentException("The programme does not belong to the selected faculty.");
            programmeName = programme.Name;
        }

        var rows = await repository.GetStudentBucketsAsync(facultyId, departmentId, programmeId, ct);
        var total = rows.Sum(row => row.StudentCount);
        var active = rows.Sum(row => row.ActiveStudentCount);
        var byLevel = rows.GroupBy(row => row.Level).OrderBy(group => group.Key)
            .Select(group => new StudentOverviewLevel(group.Key, group.Sum(row => row.StudentCount))).ToArray();
        var byProgramme = rows.GroupBy(row => new { row.ProgrammeId, row.ProgrammeName, row.DegreeType })
            .OrderBy(group => group.Key.ProgrammeName, StringComparer.Ordinal).ThenBy(group => group.Key.ProgrammeId)
            .Select(group => new StudentOverviewProgramme(group.Key.ProgrammeId, group.Key.ProgrammeName,
                group.Key.DegreeType, group.Sum(row => row.StudentCount))).ToArray();
        return new StudentOverviewResponse(
            new StudentOverviewScope(facultyId, facultyName, departmentId, departmentName, programmeId, programmeName),
            new StudentOverviewTotals(total, active, total - active), new StudentOverviewBreakdown(byLevel, byProgramme));
    }

    public async Task<TeacherOverviewResponse> GetTeachersAsync(int? facultyId, int? departmentId, CancellationToken ct)
    {
        var (facultyName, departmentName) = await ValidateDepartmentScopeAsync(facultyId, departmentId, ct);
        var rows = await repository.GetTeacherBucketsAsync(facultyId, departmentId, ct);
        var totals = new TeacherOverviewTotals(rows.Sum(row => row.TeacherCount),
            rows.Sum(row => row.ActiveTeacherCount), rows.Sum(row => row.AssignedTeacherCount));
        return new TeacherOverviewResponse(new TeacherOverviewScope(facultyId, facultyName, departmentId, departmentName),
            totals, rows.Select(row => new TeacherOverviewDepartment(
                row.DepartmentId, row.DepartmentName, row.TeacherCount, row.OfferingCount)).ToArray(),
            "allAcademicPeriods");
    }

    private async Task<(string? FacultyName, string? DepartmentName)> ValidateDepartmentScopeAsync(
        int? facultyId, int? departmentId, CancellationToken ct)
    {
        var facultyName = facultyId is int selectedFacultyId
            ? await repository.FindFacultyNameAsync(selectedFacultyId, ct)
                ?? throw new ResourceNotFoundException("Faculty not found.")
            : null;
        if (departmentId is not int selectedDepartmentId)
            return (facultyName, null);

        var department = await repository.FindDepartmentAsync(selectedDepartmentId, ct)
            ?? throw new ResourceNotFoundException("Department not found.");
        if (facultyId.HasValue && department.FacultyId != facultyId.Value)
            throw new ArgumentException("The department does not belong to the selected faculty.");
        return (facultyName, department.Name);
    }
}
