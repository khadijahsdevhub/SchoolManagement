using SchoolManagementASPBackend.Exceptions;

namespace SchoolManagementASPBackend.DTOs.Overview;

public sealed record OverviewFaculty(int Id, string Name);

public sealed record OverviewScope(int? FacultyId, string? FacultyName, IReadOnlyList<OverviewFaculty> Faculties)
{
    internal static OverviewScope Create(int[] requestedIds, IEnumerable<OverviewFaculty> matchedFaculties)
    {
        if (requestedIds.Length == 0)
            return new(null, null, []);

        var faculties = matchedFaculties.OrderBy(faculty => faculty.Id).ToArray();
        var missingIds = requestedIds.Except(faculties.Select(faculty => faculty.Id)).Order().ToArray();
        if (missingIds.Length > 0)
            throw new ResourceNotFoundException($"Faculty IDs not found: {string.Join(", ", missingIds)}.");

        var single = faculties.Length == 1 ? faculties[0] : null;
        return new(single?.Id, single?.Name, faculties);
    }
}

public sealed record FacultyOverviewTotals(int FacultyCount, int DepartmentCount, int StudentCount, int TeacherCount);
public sealed record FacultyOverviewRow(int Id, string Name, int StudentCount, int TeacherCount);
public sealed record FacultyOverviewResponse(
    OverviewScope Scope, FacultyOverviewTotals Totals, IReadOnlyList<FacultyOverviewRow> Breakdown);

public sealed record DepartmentOverviewTotals(int DepartmentCount, int ProgrammeCount, int StudentCount, int TeacherCount);
public sealed record DepartmentOverviewRow(
    int Id, string Name, int FacultyId, string FacultyName, int StudentCount, int TeacherCount);
public sealed record DepartmentOverviewResponse(
    OverviewScope Scope, DepartmentOverviewTotals Totals, IReadOnlyList<DepartmentOverviewRow> Breakdown);
