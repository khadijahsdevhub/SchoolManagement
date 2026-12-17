using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.Attendances;

public sealed record AttendanceSessionScope(int? SemesterId, int? CourseOfferingId, DateTime? From, DateTime? To);

public enum AttendanceCoverage
{
    Upcoming, UnknownRoster, NoStudentsExpected, Unmarked, PartiallyMarked, FullyMarked
}

public sealed record AttendanceSessionSummary(
    int Id, string Topic, int CourseOfferingId, string CourseCode, string CourseName,
    int SemesterId, string SemesterName, DateTime StartTime, DateTime EndTime,
    int RecordedCount, int? MarkedCount, int? ExpectedCount, int? UnmarkedCount, string Coverage);

public sealed class AttendanceSessionPage : PageMetadata
{
    public required IReadOnlyList<AttendanceSessionSummary> Sessions { get; init; }
}

public sealed record AttendanceOverviewTotals(
    int TotalSessions, int SessionsWithMarks, int FullyMarkedSessions, int UnknownRosterSessions, int UpcomingSessions,
    long RecordedCount, long VerifiedExpectedCount, long VerifiedMarkedCount, long VerifiedUnmarkedCount);

public sealed record AttendanceOverviewResponse(
    AttendanceSessionScope Scope, AttendanceOverviewTotals Totals, decimal? MarkingCoverage, decimal? PresentRate,
    IReadOnlyList<AttendanceSessionSummary> RecentSessions);
