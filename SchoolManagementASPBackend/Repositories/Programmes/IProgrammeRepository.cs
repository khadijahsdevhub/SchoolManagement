using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Programmes;

namespace SchoolManagementASPBackend.Repositories.Programmes
{
    public interface IProgrammeRepository
    {
        Task<Programme> CreateAsync(Programme programme, CancellationToken cancellationToken);

        Task<(List<ProgrammeReadResponse> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery, int[] departmentIds, string? searchTerm, CancellationToken cancellationToken);

        Task<List<ProgrammeReadResponse>> GetOverviewAsync(int[] departmentIds, CancellationToken cancellationToken);
        Task<int[]> GetExistingDepartmentIdsAsync(int[] departmentIds, CancellationToken cancellationToken);
        Task<ProgrammeDetailsResponse?> GetReadByIdAsync(int id, CancellationToken cancellationToken);
        Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
        Task<(List<ProgrammeStudentResponse> Items, int TotalCount)> GetStudentsAsync(
            int id, PageQuery pageQuery, int? level, int? admissionYear, CancellationToken cancellationToken);

        Task<Programme?> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task UpdateAsync(Programme programme, CancellationToken cancellationToken);

        Task DeleteAsync(Programme programme, CancellationToken cancellationToken);

        Task<bool> CodeExistsAsync(string code, int? excludeProgrammeId, CancellationToken cancellationToken);


    }
}
