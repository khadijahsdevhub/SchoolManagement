using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.AcademicSessions
{
    public interface IAcademicSessionRepository
    {
        Task<AcademicSession> CreateAsync(AcademicSession academicSession);

        Task<(List<AcademicSession> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken);

        Task<AcademicSession?> GetByIdAsync(int id);

        Task<AcademicSession?> GetByNameAsync(string name);

        Task<AcademicSession> UpdateAsync(AcademicSession academicSession);

        Task<bool> DeleteAsync(AcademicSession academicSession);

        Task<bool> HasSemestersAsync(int academicSessionId);
    }
}