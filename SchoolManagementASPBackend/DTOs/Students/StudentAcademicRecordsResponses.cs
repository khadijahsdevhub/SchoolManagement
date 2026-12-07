using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.Students;

public sealed record StudentEnrollmentItem(
    int Id, int StudentId, int CourseId, string CourseCode, string CourseName,
    int CourseOfferingId, int AcademicSessionId, string AcademicSessionName,
    int SemesterId, string SemesterName, DateTime EnrollmentDate, string Status);

public sealed class StudentEnrollmentsPage : PageMetadata
{
    public required IReadOnlyList<StudentEnrollmentItem> Enrollments { get; init; }
}

public sealed record StudentAttendanceItem(
    int Id, int StudentId, int ClassSessionId, string ClassTopic, DateTime ClassStartTime,
    int CourseId, string CourseCode, string CourseName, string Status);

public sealed record StudentAttendanceCounts(int Present, int Absent, int Late);

public sealed class StudentAttendancePage : PageMetadata
{
    public required IReadOnlyList<StudentAttendanceItem> Attendances { get; init; }
    public required StudentAttendanceCounts StatusCounts { get; init; }
}
