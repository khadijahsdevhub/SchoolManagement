using SchoolManagementASPBackend.DTOs.AcademicSessions;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.AcademicSessions
{
    public interface IAcademicSessionService
    {
        Task<AcademicSessionResponse> CreateAsync(
            CreateAcademicSessionRequest request);

        Task<AcademicSessionPaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken);

        Task<AcademicSessionResponse> GetByIdAsync(int id);

        Task<AcademicSessionResponse> UpdateAsync(
            int id,
            UpdateAcademicSessionRequest request);

        Task<bool> DeleteAsync(int id);
    }
}
