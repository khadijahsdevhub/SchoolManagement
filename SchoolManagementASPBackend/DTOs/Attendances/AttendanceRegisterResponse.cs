using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.Attendances;

public sealed record AttendanceSessionHeader(
    int Id, string Topic, int CourseOfferingId, string CourseCode, string CourseName, string TeacherName,
    int SemesterId, string SemesterName, DateTime StartTime, DateTime EndTime);

public sealed record AttendanceRegisterTotals(
    int? ExpectedCount, int RecordedCount, int? MarkedCount, int? UnmarkedCount, int? OutsideRosterMarkedCount,
    int? PresentCount, int? AbsentCount, int? LateCount);

public sealed record AttendanceRegisterMark(int Id, string Status, byte[] Version);

public sealed record AttendanceRegisterStudent(
    int StudentId, string StudentName, string MatricNumber, string Eligibility, AttendanceRegisterMark? Mark);

public sealed class AttendanceRegisterResponse : PageMetadata
{
    public required AttendanceSessionHeader Session { get; init; }
    public required string RosterState { get; init; }
    public DateTime? EligibilityInstantUtc { get; init; }
    public required AttendanceRegisterTotals Totals { get; init; }
    public required IReadOnlyList<AttendanceRegisterStudent> Students { get; init; }
}
