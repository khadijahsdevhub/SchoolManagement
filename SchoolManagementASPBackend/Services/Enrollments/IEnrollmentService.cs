using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Students;

namespace SchoolManagementASPBackend.Services.Enrollments
{
    public interface IEnrollmentService
    {
        Task<StudentEnrollmentsPage> GetStudentEnrollmentsAsync(
            int studentId, PageQuery pageQuery, int? academicSessionId, int? semesterId,
            CancellationToken cancellationToken);

        Task<EnrollmentResponse> EnrollAsync(
           int userId,
           CreateEnrollmentRequest request,
           CancellationToken cancellationToken);

        Task<EnrollmentResponse> DropAsync(
            int userId,
            int enrollmentId,
            CancellationToken cancellationToken);

        Task<EnrollmentResponse> GetMineByIdAsync(
            int userId,
            int enrollmentId,
            CancellationToken cancellationToken);

        Task<EnrollmentPaginationResponse> GetMineAsync(
            PageQuery pageQuery,
            int userId,
            CancellationToken cancellationToken);

        Task<EnrollmentResponse> GetByIdAsync(
            int enrollmentId,
            CancellationToken cancellationToken);

        Task<EnrollmentPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            CancellationToken cancellationToken, int? courseOfferingId = null, int? semesterId = null,
            string? status = null, string? searchTerm = null);

        Task<EnrollmentOverviewResponse> GetOverviewAsync(int semesterId, CancellationToken cancellationToken);
    }
}
