using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Teachers
{
    public interface ITeacherService
    {
        Task<TeacherPaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken);

        Task<TeacherResponse> GetByIdAsync(int id);

        Task<TeacherPaginationResponse> GetByDepartmentIdAsync(
            PageQuery pageQuery,
            int departmentId, CancellationToken cancellationToken, bool? isActive = null);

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
