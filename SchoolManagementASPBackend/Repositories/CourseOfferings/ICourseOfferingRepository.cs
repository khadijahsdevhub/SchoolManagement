using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.CourseOfferings
{
    public interface ICourseOfferingRepository
    {
        Task<(List<CourseOfferingResponse> Items, int TotalCount)> GetAllCourseOfferingsAsync(PageQuery pageQuery, CancellationToken cancellationToken,
            int? courseId = null, int? academicSessionId = null, int? semesterId = null,
            int? departmentId = null, int? teacherId = null, string? searchTerm = null, int? programmeId = null);

        Task<CourseOfferingResponse?> GetCourseOfferingByIdAsync(int id, CancellationToken cancellationToken, bool includeEnrollmentCounts = false);
        Task<CourseOfferingResponse> CreateCourseOfferingAsync(CourseOffering courseOffering, CancellationToken cancellationToken);

        Task UpdateCourseOfferingAsync(int id, CourseOffering courseOffering, CancellationToken cancellationToken);

        Task<CourseOfferingOverviewResponse> GetOverviewAsync(CourseOfferingOverviewScope scope, CancellationToken cancellationToken);

        Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken);
        Task<bool> ExistsForCourseAndSemesterAsync( int courseId, int semesterId, int? excludeId, CancellationToken cancellationToken);

    }
}
