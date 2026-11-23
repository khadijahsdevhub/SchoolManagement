using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.CourseOfferings
{
    public interface ICourseOfferingRepository
    {
        Task<(List<CourseOffering> Items, int TotalCount)> GetAllCourseOfferingsAsync(PageQuery pageQuery, CancellationToken cancellationToken);

        Task<CourseOffering?> GetCourseOfferingByIdAsync(int id, CancellationToken cancellationToken);
        Task<CourseOffering> CreateCourseOfferingAsync(CourseOffering courseOffering, CancellationToken cancellationToken);

        Task UpdateCourseOfferingAsync(int id, CourseOffering courseOffering, CancellationToken cancellationToken);

        Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken);
        Task<bool> ExistsForCourseAndSemesterAsync( int courseId, int semesterId, int? excludeId, CancellationToken cancellationToken);

    }
}
