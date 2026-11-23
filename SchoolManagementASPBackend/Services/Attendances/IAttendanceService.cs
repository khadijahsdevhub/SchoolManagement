using SchoolManagementASPBackend.DTOs.Attendances;

namespace SchoolManagementASPBackend.Services.Attendances
{
    public interface IAttendanceService
    {
        Task<AttendanceResponse> MarkAsync(
            AttendanceRequest request, int userId,
            bool isAdmin, CancellationToken ct);

        Task<IReadOnlyList<AttendanceResponse>> MarkBulkAsync(
            BulkAttendanceRequest request, int userId,
            bool isAdmin, CancellationToken ct);

        Task<AttendanceResponse> UpdateAsync(
            int id, string status, int userId,
            bool isAdmin, CancellationToken ct);

        Task<IReadOnlyList<AttendanceResponse>> GetByClassSessionAsync(
            int classSessionId, int userId,
            bool isAdmin, CancellationToken ct);

        Task<IReadOnlyList<AttendanceResponse>> GetMyAttendanceAsync(
            int userId, CancellationToken ct);

        Task<AttendanceSummaryResponse> GetSummaryAsync(
            int studentId, int courseOfferingId,
            int userId, bool isAdmin,
            CancellationToken ct);
    }
}