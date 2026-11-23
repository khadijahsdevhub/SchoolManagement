using SchoolManagementASPBackend.DTOs.StudentProgress;

namespace SchoolManagementASPBackend.Services.StudentProgress
{
    public interface IStudentProgressService
    {
        Task<StudentProgressResponse> GetProgressAsync(
        int studentId,
        CancellationToken cancellationToken);
    }
}
