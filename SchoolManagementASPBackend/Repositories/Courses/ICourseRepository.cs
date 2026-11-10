using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Courses
{
    public interface ICourseRepository
    {
        Task<Course> CreateAsync(Course course);

        Task<List<Course>> GetAllAsync();

        Task<Course?> GetByIdAsync(int id);

        Task<Course?> GetByCodeAsync(string code);

        Task<Course> UpdateAsync(Course course);

        Task<bool> DeleteAsync(Course course);

        Task<bool> DepartmentExistsAsync(int departmentId);

        Task<bool> HasCourseOfferingsAsync(int courseId);
    }
}