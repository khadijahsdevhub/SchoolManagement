
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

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

        Task<(List<Result> Items, int TotalCount)> GetTeacherResultsAsync(
            PageQuery pageQuery,
            int userId, CancellationToken ct);

        Task<(List<Result> Items, int TotalCount)> GetSubmittedResultsAsync(
            PageQuery pageQuery,
            CancellationToken ct);

        Task<(int Count, int CreditUnits, int WeightedPoints)> GetPublishedSemesterTotalsAsync(
            int studentId, int semesterId, CancellationToken ct);

        Task<List<Result>> GetStudentPublishedResultsAsync(
            int studentId, CancellationToken ct);

        Task<(List<Result> Items, int TotalCount)> GetStudentPublishedResultsPageAsync(
            PageQuery pageQuery,
            int studentId, CancellationToken ct, int? semesterId = null);

        Task<List<Enrollment>> GetStudentEnrollmentsAsync(
            int studentId, CancellationToken ct, int? semesterId = null);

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

