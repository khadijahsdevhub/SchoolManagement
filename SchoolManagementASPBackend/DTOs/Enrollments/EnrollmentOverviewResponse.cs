namespace SchoolManagementASPBackend.DTOs.Enrollments;

public sealed record EnrollmentCounts(int TotalCount, int EnrolledCount, int DroppedCount, int CompletedCount);

public sealed record EnrollmentOverviewScope(int SemesterId);

public sealed class EnrollmentOfferingBreakdown
{
    public int CourseOfferingId { get; init; }
    public required string CourseCode { get; init; }
    public required string CourseName { get; init; }
    public int TotalCount { get; init; }
    public int EnrolledCount { get; init; }
    public int DroppedCount { get; init; }
    public int CompletedCount { get; init; }
}

public sealed record EnrollmentOverviewResponse(
    EnrollmentOverviewScope Scope, EnrollmentCounts Totals, IReadOnlyList<EnrollmentOfferingBreakdown> Breakdown);
