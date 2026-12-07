using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Attendances;

public interface IAttendanceSessionSummaryRepository
{
    Task<AttendanceSessionPage> ReadDirectoryAsync(
        AttendanceSessionScope scope, AttendanceCoverage? coverage, PageQuery pageQuery, CancellationToken ct);
    Task<AttendanceOverviewResponse> ReadOverviewAsync(AttendanceSessionScope scope, CancellationToken ct);
}
