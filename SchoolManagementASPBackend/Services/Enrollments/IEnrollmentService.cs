using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Enrollments
{
    public interface IEnrollmentService
    {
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
            CancellationToken cancellationToken, int? courseOfferingId = null);
    }
}
