using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Programmes
{
    public interface IProgrammeService
    {
        Task<ProgrammeResponse> CreateAsync(CreateProgrammeRequest request, CancellationToken cancellationToken);

        Task<ProgrammePaginationResponse> GetAllAsync(
            PageQuery pageQuery, int[] departmentIds, string? searchTerm, CancellationToken cancellationToken);

        Task<ProgrammeOverviewResponse> GetOverviewAsync(int[] departmentIds, CancellationToken cancellationToken);
        Task<ProgrammeDetailsResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
        Task<ProgrammeRosterResponse> GetStudentsAsync(
            int id, PageQuery pageQuery, int? level, int? admissionYear, CancellationToken cancellationToken);

        Task<ProgrammeResponse> UpdateAsync(int id, UpdateProgrammeRequest request, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    }
}
