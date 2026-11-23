
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Results
{
    public interface IResultRepository
    {
        Task<Enrollment?> GetEnrollmentAsync(
            int enrollmentId, CancellationToken ct);

        Task<Result?> GetByIdAsync(
            int resultId, CancellationToken ct);

        Task<Result?> GetByEnrollmentIdAsync(
            int enrollmentId, CancellationToken ct);

        Task<List<Result>> GetTeacherResultsAsync(
            int userId, CancellationToken ct);

        Task<List<Result>> GetSubmittedResultsAsync(
            CancellationToken ct);

        Task<List<Result>> GetStudentPublishedResultsAsync(
            int studentId, CancellationToken ct);

        Task<List<Enrollment>> GetStudentEnrollmentsAsync(
            int studentId, CancellationToken ct);

        Task<int?> GetStudentIdByUserIdAsync(
            int userId, CancellationToken ct);

        Task<bool> IsAssignedTeacherAsync(
            int courseOfferingId,
            int userId,
            CancellationToken ct);

        Task AddAsync(Result result, CancellationToken ct);

        Task AddAuditAsync(ResultAudit audit, CancellationToken ct);

        Task SaveChangesAsync(CancellationToken ct);
    }
}

