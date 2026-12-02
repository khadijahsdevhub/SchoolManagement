using SchoolManagementASPBackend.DTOs.Courses;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Courses
{
    public interface ICourseService
    {
        Task<CourseResponse> CreateAsync(CreateCourseRequest request);

        Task<CoursePaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int[]? departmentIds = null, int? facultyId = null, string? searchTerm = null);

        Task<CourseOverviewResponse> GetOverviewAsync(CourseOverviewScope scope, CancellationToken cancellationToken);

        Task<CourseResponse> GetByIdAsync(int id);

        Task<CourseResponse> UpdateAsync(int id, UpdateCourseRequest request);

        Task<bool> DeleteAsync(int id);
    }
}
