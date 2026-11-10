using SchoolManagementASPBackend.DTOs.AcademicSessions;

namespace SchoolManagementASPBackend.Services.AcademicSessions
{
    public interface IAcademicSessionService
    {
        Task<AcademicSessionResponse> CreateAsync(
            CreateAcademicSessionRequest request);

        Task<List<AcademicSessionResponse>> GetAllAsync();

        Task<AcademicSessionResponse> GetByIdAsync(int id);

        Task<AcademicSessionResponse> UpdateAsync(
            int id,
            UpdateAcademicSessionRequest request);

        Task<bool> DeleteAsync(int id);
    }
}
