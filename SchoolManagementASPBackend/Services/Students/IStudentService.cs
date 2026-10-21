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

        Task<StudentResponse> UpdateStudentAsync(
            int id,
            CreateStudentRequest request,
            CancellationToken cancellationToken);

        Task<StudentPaginationResponse> GetStudentsAsync(
            StudentQueryParameters parameters,
            CancellationToken cancellationToken);
    }
}