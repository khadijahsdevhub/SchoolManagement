using SchoolManagementASPBackend.DTOs.Courses;

namespace SchoolManagementASPBackend.Services.Courses
{
    public interface ICourseService
    {
        Task<CourseResponse> CreateAsync(CreateCourseRequest request);

        Task<List<CourseResponse>> GetAllAsync();

        Task<CourseResponse> GetByIdAsync(int id);

        Task<CourseResponse> UpdateAsync(int id, UpdateCourseRequest request);

        Task<bool> DeleteAsync(int id);
    }
}