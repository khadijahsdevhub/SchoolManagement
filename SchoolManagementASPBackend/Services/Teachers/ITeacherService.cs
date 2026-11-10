using SchoolManagementASPBackend.DTOs.Teachers;

namespace SchoolManagementASPBackend.Services.Teachers
{
    public interface ITeacherService
    {
        Task<IReadOnlyList<TeacherResponse>> GetAllAsync();

        Task<TeacherResponse> GetByIdAsync(int id);

        Task<IReadOnlyList<TeacherResponse>> GetByDepartmentIdAsync(
            int departmentId);

        Task<TeacherResponse> UpdateAsync(
            int id,
            UpdateTeacherRequest request);

        Task<TeacherResponse> DeactivateAsync(
            int id,
            int adminUserId,
            CancellationToken cancellationToken = default);

        Task<TeacherResponse> ReactivateAsync(
            int id,
            int adminUserId,
            CancellationToken cancellationToken = default);
    }
}
