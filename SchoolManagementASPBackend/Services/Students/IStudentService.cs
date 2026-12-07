using SchoolManagementASPBackend.DTOs.Students;

namespace SchoolManagementASPBackend.Services.Students
{
    public interface IStudentService
    {
        Task<StudentResponse> CreateStudentAsync(
            CreateStudentRequest request,
            CancellationToken cancellationToken);

        Task<StudentResponse?> GetStudentByIdAsync(
            int id,
            CancellationToken cancellationToken);

        Task<StudentResponse?> GetAdminStudentByIdAsync(int id, CancellationToken cancellationToken);

        Task<StudentResponse> UpdateProfileAsync(
            int id, UpdateStudentProfileRequest request, CancellationToken cancellationToken);

        Task<StudentResponse> SetAccountStatusAsync(
            int id, bool isActive, int adminUserId, CancellationToken cancellationToken);

        Task<StudentResponse> UpdateStudentAsync(
            int id,
            CreateStudentRequest request,
            CancellationToken cancellationToken);

        Task<StudentPaginationResponse> GetStudentsAsync(
            StudentQueryParameters parameters,
            CancellationToken cancellationToken);

        Task<StudentPaginationResponse> GetAdminStudentsAsync(
            StudentQueryParameters parameters, CancellationToken cancellationToken);
    }
}
