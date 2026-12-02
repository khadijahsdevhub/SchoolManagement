using SchoolManagementASPBackend.DTOs.StudentProgress;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.StudentProgress
{
    public interface IStudentProgressService
    {
        Task<StudentProgressResponse> GetProgressAsync(
        PageQuery pageQuery,
        int studentId,
        CancellationToken cancellationToken);
    }
}
