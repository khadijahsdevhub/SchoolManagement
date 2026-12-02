using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Courses;

namespace SchoolManagementASPBackend.Repositories.Courses
{
    public interface ICourseRepository
    {
        Task<Course> CreateAsync(Course course);

        Task<(List<Course> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int[]? departmentIds = null, int? facultyId = null, string? searchTerm = null);

        Task<CourseOverviewResponse> GetOverviewAsync(CourseOverviewScope scope, CancellationToken cancellationToken);

        Task<Course?> GetByIdAsync(int id);

        Task<Course?> GetByCodeAsync(string code);

        Task<Course> UpdateAsync(Course course);

        Task<bool> DeleteAsync(Course course);

        Task<bool> DepartmentExistsAsync(int departmentId);

        Task<bool> HasCourseOfferingsAsync(int courseId);
    }
}
