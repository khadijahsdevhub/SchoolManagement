using SchoolManagementASPBackend.DTOs.Courses;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Courses
{
    public interface ICourseService
    {
        Task<CourseResponse> CreateAsync(CreateCourseRequest request);

        Task<CoursePaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? departmentId = null);

        Task<CourseResponse> GetByIdAsync(int id);

        Task<CourseResponse> UpdateAsync(int id, UpdateCourseRequest request);

        Task<bool> DeleteAsync(int id);
    }
}
