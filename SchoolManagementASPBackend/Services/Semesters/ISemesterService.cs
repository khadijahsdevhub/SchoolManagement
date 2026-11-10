
using SchoolManagementASPBackend.DTOs.Semesters;

namespace SchoolManagementASPBackend.Services.Semesters
{
    public interface ISemesterService
    {
        Task<SemesterResponse> CreateAsync(CreateSemesterRequest request);
        Task<List<SemesterResponse>> GetAllAsync();
        Task<SemesterResponse> GetByIdAsync(int id);
        Task<SemesterResponse> UpdateAsync(int id, UpdateSemesterRequest request);
        Task<bool> DeleteAsync(int id);
    }
}

