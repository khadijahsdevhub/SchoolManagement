namespace SchoolManagementASPBackend.DTOs.Programmes;

public sealed record ProgrammeOverviewScope(int[] DepartmentIds);
public sealed record ProgrammeOverviewTotals(int ProgrammeCount, int DepartmentCount, int StudentCount);
public sealed record ProgrammeOverviewRow(int Id, string Name, int StudentCount);
public sealed record ProgrammeDegreeTypeRow(string DegreeType, int ProgrammeCount);
public sealed record ProgrammeOverviewResponse(
    ProgrammeOverviewScope Scope,
    ProgrammeOverviewTotals Totals,
    IReadOnlyList<ProgrammeOverviewRow> Breakdown,
    IReadOnlyList<ProgrammeDegreeTypeRow> DegreeTypeBreakdown);
