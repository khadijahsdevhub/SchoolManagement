namespace SchoolManagementASPBackend.DTOs.Courses;

public sealed record CourseOverviewScope(int? FacultyId, int? DepartmentId, int? SemesterId);
public sealed record CourseOverviewTotals(int CourseCount, int DepartmentCount, long TotalCreditUnits, int? OfferedCourseCount);
public sealed record CourseDepartmentBreakdown(int DepartmentId, string DepartmentName, int CourseCount);
public sealed record CourseCreditUnitBreakdown(int CreditUnits, int CourseCount);
public sealed record CourseOverviewResponse(
    CourseOverviewScope Scope, CourseOverviewTotals Totals,
    IReadOnlyList<CourseDepartmentBreakdown> ByDepartment, IReadOnlyList<CourseCreditUnitBreakdown> ByCreditUnits);
