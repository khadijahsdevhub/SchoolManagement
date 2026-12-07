using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Students;

namespace SchoolManagementASPBackend.Services.Attendances
{
    public interface IAttendanceService
    {
        Task<StudentAttendancePage> GetStudentAttendanceAsync(
            int studentId, PageQuery pageQuery, int? academicSessionId, int? semesterId, int? courseId,
            CancellationToken cancellationToken);

        Task<AttendanceResponse> MarkAsync(
            AttendanceRequest request, int userId,
            bool isAdmin, CancellationToken ct);

        Task<IReadOnlyList<AttendanceResponse>> MarkBulkAsync(
            BulkAttendanceRequest request, int userId,
            bool isAdmin, CancellationToken ct);

        Task<AttendanceResponse> UpdateAsync(
            int id, string status, int userId,
            bool isAdmin, CancellationToken ct);

        Task<AttendancePaginationResponse> GetByClassSessionAsync(
            PageQuery pageQuery,
            int classSessionId, int userId,
            bool isAdmin, CancellationToken ct);

        Task<AttendancePaginationResponse> GetMyAttendanceAsync(
            PageQuery pageQuery,
            int userId, CancellationToken ct);

        Task<AttendanceSummaryResponse> GetSummaryAsync(
            int studentId, int courseOfferingId,
            int userId, bool isAdmin,
            CancellationToken ct);
    }
}
