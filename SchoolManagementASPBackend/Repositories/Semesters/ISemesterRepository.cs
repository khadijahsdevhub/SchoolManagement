using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Semesters
{
    public interface ISemesterRepository
    {
        Task<Semester> CreateAsync(Semester semester);
        Task<(List<Semester> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? academicSessionId = null);
        Task<Semester?> GetByIdAsync(int id);
        Task<AcademicSession?> GetAcademicSessionByIdAsync(int academicSessionId);
        Task<bool> ExistsByNameAsync(
            int academicSessionId,
            string name,
            int? excludeSemesterId = null);
        Task<Semester> UpdateAsync(Semester semester);
        Task<bool> DeleteAsync(Semester semester);
        Task<bool> HasCourseOfferingsAsync(int semesterId);
        Task<bool> AcademicSessionExistsAsync(int academicSessionId);
    }
}