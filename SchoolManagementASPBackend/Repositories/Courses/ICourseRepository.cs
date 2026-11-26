using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Courses
{
    public interface ICourseRepository
    {
        Task<Course> CreateAsync(Course course);

        Task<(List<Course> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? departmentId = null);

        Task<Course?> GetByIdAsync(int id);

        Task<Course?> GetByCodeAsync(string code);

        Task<Course> UpdateAsync(Course course);

        Task<bool> DeleteAsync(Course course);

        Task<bool> DepartmentExistsAsync(int departmentId);

        Task<bool> HasCourseOfferingsAsync(int courseId);
    }
}
