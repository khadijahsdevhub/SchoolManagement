using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.CourseOfferings
{
    public interface ICourseOfferingService
    {
        Task<CourseOfferingPaginationResponse> GetAllCourseOfferingsAsync(PageQuery pageQuery, CancellationToken cancellationToken,
            int? courseId = null, int? academicSessionId = null, int? semesterId = null,
            int? departmentId = null, int? teacherId = null, string? searchTerm = null, int? programmeId = null);

        Task<CourseOfferingResponse> GetCourseOfferingByIdAsync(int id, CancellationToken cancellationToken);

        Task<CourseOfferingResponse> CreateCourseOfferingAsync(CourseOfferingRequest request, CancellationToken cancellationToken);

        Task<CourseOfferingResponse> UpdateCourseOfferingAsync(int id, CourseOfferingRequest request, CancellationToken cancellationToken);

        Task<CourseOfferingOverviewResponse> GetOverviewAsync(CourseOfferingOverviewScope scope, CancellationToken cancellationToken);

        Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken);

    }
}
