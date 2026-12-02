
using SchoolManagementASPBackend.DTOs.Semesters;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Semesters
{
    public interface ISemesterService
    {
        Task<SemesterResponse> CreateAsync(CreateSemesterRequest request);
        Task<SemesterPaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? academicSessionId = null);
        Task<SemesterResponse> GetByIdAsync(int id);
        Task<SemesterResponse> UpdateAsync(int id, UpdateSemesterRequest request);
        Task<bool> DeleteAsync(int id);
    }
}

