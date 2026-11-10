using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Teachers
{
    public interface ITeacherRepository
    {
        Task<Teacher?> GetByIdAsync(int id);

        Task<Teacher?> GetByUserIdAsync(int userId);

        Task<List<Teacher>> GetAllAsync();

        Task<List<Teacher>> GetByDepartmentIdAsync(int departmentId);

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