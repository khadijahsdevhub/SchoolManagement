using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Enrollments
{
    public interface IEnrollmentRepository
    {
        Task<Student?> GetStudentByUserIdAsync( int userId, CancellationToken cancellationToken);

        Task<CourseOffering?> GetCourseOfferingByIdAsync( int courseOfferingId, CancellationToken cancellationToken);

        Task<Enrollment?> GetByStudentAndOfferingAsync(
            int studentId,
            int courseOfferingId,
            CancellationToken cancellationToken);

        Task<Enrollment?> GetByIdAsync(
            int id, 
            CancellationToken cancellationToken);

        Task<(List<Enrollment> Items, int TotalCount)> GetByStudentIdAsync(
            PageQuery pageQuery,
            int studentId,
            CancellationToken cancellationToken);

        Task<(List<Enrollment> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery,
            CancellationToken cancellationToken, int? courseOfferingId = null);

        Task<Enrollment> CreateAsync(
            Enrollment enrollment,
            CancellationToken cancellationToken);

        Task<Enrollment> UpdateAsync(
            Enrollment enrollment,
            CancellationToken cancellationToken);


    }
}
