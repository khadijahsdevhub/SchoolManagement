using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.ClassSessions
{
    public interface IClassSessionRepository
    {
        Task<ClassSession> CreateAsync(
            ClassSession session,
            CancellationToken cancellationToken);

        Task<List<ClassSession>> GetAllAsync(
            int? courseOfferingId,
            DateTime? from,
            DateTime? to,
            CancellationToken cancellationToken);

        Task<ClassSession?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken);

        Task<ClassSession> UpdateAsync(
            ClassSession session,
            CancellationToken cancellationToken);

        Task DeleteAsync(
            ClassSession session,
            CancellationToken cancellationToken);

        Task<bool> CourseOfferingExistsAsync(
            int courseOfferingId,
            CancellationToken cancellationToken);

        Task<int?> GetTeacherIdAsync(
            int courseOfferingId,
            CancellationToken cancellationToken);

        Task<bool> HasSchedulingConflictAsync(
            int teacherId,
            DateTime startTime,
            DateTime endTime,
            int? excludeSessionId,
            CancellationToken cancellationToken);

        Task<bool> HasAttendancesAsync(
            int sessionId,
            CancellationToken cancellationToken);

        Task<bool> IsStudentEnrolledAsync(
            int userId,
            int courseOfferingId,
            CancellationToken cancellationToken);

        Task<bool> IsAssignedTeacherAsync(
    int courseOfferingId,
    int userId,
    CancellationToken cancellationToken);
    }
}