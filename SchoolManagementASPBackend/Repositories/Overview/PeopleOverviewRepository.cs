using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Overview;

internal sealed record OverviewDepartment(string Name, int FacultyId);
internal sealed record OverviewProgramme(string Name, int DepartmentId, int FacultyId);
internal sealed record StudentOverviewBucket(
    int ProgrammeId, string ProgrammeName, string DegreeType, int Level, int StudentCount, int ActiveStudentCount);
internal sealed record TeacherOverviewBucket(
    int DepartmentId, string DepartmentName, int TeacherCount, int ActiveTeacherCount,
    int AssignedTeacherCount, int OfferingCount);

public sealed class PeopleOverviewRepository(SchoolDbContext context)
{
    internal Task<string?> FindFacultyNameAsync(int id, CancellationToken ct) =>
        context.Faculties.Where(faculty => faculty.Id == id).Select(faculty => faculty.Name).SingleOrDefaultAsync(ct);

    internal Task<OverviewDepartment?> FindDepartmentAsync(int id, CancellationToken ct) =>
        context.Departments.Where(department => department.Id == id)
            .Select(department => new OverviewDepartment(department.Name, department.FacultyId)).SingleOrDefaultAsync(ct);

    internal Task<OverviewProgramme?> FindProgrammeAsync(int id, CancellationToken ct) =>
        context.Programmes.Where(programme => programme.Id == id)
            .Select(programme => new OverviewProgramme(programme.Name, programme.DepartmentId, programme.Department.FacultyId))
            .SingleOrDefaultAsync(ct);

    internal Task<List<StudentOverviewBucket>> GetStudentBucketsAsync(
        int? facultyId, int? departmentId, int? programmeId, CancellationToken ct)
    {
        var students = context.Students.AsNoTracking();
        if (facultyId.HasValue)
            students = students.Where(student => student.Programme.Department.FacultyId == facultyId.Value);
        if (departmentId.HasValue)
            students = students.Where(student => student.Programme.DepartmentId == departmentId.Value);
        if (programmeId.HasValue)
            students = students.Where(student => student.ProgrammeId == programmeId.Value);

        return students.GroupBy(student => new
            {
                student.ProgrammeId, student.Programme.Name, student.Programme.DegreeType, student.Level
            })
            .Select(group => new StudentOverviewBucket(
                group.Key.ProgrammeId, group.Key.Name, group.Key.DegreeType, group.Key.Level,
                group.Count(), group.Count(student => student.User.IsActive)))
            .ToListAsync(ct);
    }

    internal Task<List<TeacherOverviewBucket>> GetTeacherBucketsAsync(
        int? facultyId, int? departmentId, CancellationToken ct)
    {
        var departments = context.Departments.AsNoTracking().Where(department => department.Teachers.Any());
        if (facultyId.HasValue)
            departments = departments.Where(department => department.FacultyId == facultyId.Value);
        if (departmentId.HasValue)
            departments = departments.Where(department => department.Id == departmentId.Value);

        return departments.OrderBy(department => department.Name).ThenBy(department => department.Id)
            .Select(department => new TeacherOverviewBucket(
                department.Id, department.Name, department.Teachers.Count,
                department.Teachers.Count(teacher => teacher.User.IsActive),
                department.Teachers.Count(teacher => teacher.CourseOfferings.Any()),
                context.CourseOfferings.Count(offering => offering.Teacher.DepartmentId == department.Id)))
            .ToListAsync(ct);
    }
}
