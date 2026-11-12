using SchoolManagementASPBackend.DTOs.Enrollments;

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

        Task<List<EnrollmentResponse>> GetMineAsync(
            int userId,
            CancellationToken cancellationToken);

        Task<EnrollmentResponse> GetByIdAsync(
            int enrollmentId,
            CancellationToken cancellationToken);

        Task<List<EnrollmentResponse>> GetAllAsync(
            CancellationToken cancellationToken);
    }
}
