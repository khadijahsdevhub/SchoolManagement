using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Attendances
{
    public interface IAttendanceRepository
    {
        Task<ClassSession?> GetClassSessionAsync(
            int id, CancellationToken ct);

        Task<Student?> GetStudentAsync(
            int id, CancellationToken ct);

        Task<int?> GetTeacherIdByUserIdAsync(
            int userId, CancellationToken ct);

        Task<int?> GetStudentIdByUserIdAsync(
            int userId, CancellationToken ct);

        Task<bool> IsEnrolledAsync(
            int studentId, int courseOfferingId,
            CancellationToken ct);

        Task<Attendance?> GetByIdAsync(
            int id, CancellationToken ct);

        Task<Attendance?> GetByStudentAndSessionAsync(
            int studentId, int classSessionId,
            CancellationToken ct);

        Task<List<Attendance>> GetByClassSessionAsync(
            int classSessionId, CancellationToken ct);

        Task<List<Attendance>> GetByStudentAsync(
            int studentId, CancellationToken ct);

        Task<List<Attendance>> GetByStudentAndOfferingAsync(
            int studentId, int courseOfferingId,
            CancellationToken ct);

        Task<int> CountSessionsAsync(
            int courseOfferingId, CancellationToken ct);

        Task AddAsync(
            Attendance attendance, CancellationToken ct);

        Task AddRangeAsync(
            List<Attendance> attendances, CancellationToken ct);

        Task<bool> IsAssignedTeacherAsync(
    int userId,
    int courseOfferingId,
    CancellationToken ct);

        Task SaveChangesAsync(CancellationToken ct);
    }
}