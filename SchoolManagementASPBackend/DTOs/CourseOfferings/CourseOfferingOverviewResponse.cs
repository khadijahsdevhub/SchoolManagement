namespace SchoolManagementASPBackend.DTOs.CourseOfferings;

public sealed record CourseOfferingOverviewScope(int? AcademicSessionId, int? SemesterId, int? DepartmentId);

public sealed record CourseOfferingOverviewTotals(
    int OfferingCount, int DistinctCourseCount, int DistinctTeacherCount, int ActiveEnrollmentCount);

public sealed record CourseOfferingDepartmentBreakdown(
    int DepartmentId, string DepartmentName, int OfferingCount, int ActiveEnrollmentCount);

public sealed record CourseOfferingOverviewResponse(
    CourseOfferingOverviewScope Scope, CourseOfferingOverviewTotals Totals,
    IReadOnlyList<CourseOfferingDepartmentBreakdown> Breakdown);
