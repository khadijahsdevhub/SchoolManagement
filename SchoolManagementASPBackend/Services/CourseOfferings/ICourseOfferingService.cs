using SchoolManagementASPBackend.DTOs.CourseOfferings;

namespace SchoolManagementASPBackend.Services.CourseOfferings
{
    public interface ICourseOfferingService
    {
        Task<IReadOnlyList<CourseOfferingResponse>> GetAllCourseOfferingsAsync(CancellationToken cancellationToken);

        Task<CourseOfferingResponse> GetCourseOfferingByIdAsync(int id, CancellationToken cancellationToken);

        Task<CourseOfferingResponse> CreateCourseOfferingAsync(CourseOfferingRequest request, CancellationToken cancellationToken);

        Task<CourseOfferingResponse> UpdateCourseOfferingAsync(int id, CourseOfferingRequest request, CancellationToken cancellationToken);

        Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken);

    }
}
