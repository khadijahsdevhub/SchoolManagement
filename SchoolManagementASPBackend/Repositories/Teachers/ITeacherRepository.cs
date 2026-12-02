using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Teachers
{
    public interface ITeacherRepository
    {
        Task<Teacher?> GetByIdAsync(int id);

        Task<Teacher?> GetByUserIdAsync(int userId);

        Task<(List<Teacher> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken);

        Task<(List<Teacher> Items, int TotalCount)> GetByDepartmentIdAsync(PageQuery pageQuery, int departmentId, CancellationToken cancellationToken, bool? isActive = null);

        Task<Teacher> UpdateAsync(Teacher teacher);

        Task<bool> ExistsAsync(int id);

        Task<bool> ExistsByUserIdAsync(int userId);

        Task<bool> DepartmentExistsAsync(int departmentId);

        Task<bool> HasCourseOfferingsAsync(int teacherId);

        Task UpdateAccountStatusAsync(
            int teacherId,
            bool isActive,
            int? adminUserId,
            CancellationToken cancellationToken = default);

    }
}