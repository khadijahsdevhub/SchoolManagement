using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Programmes
{
    public interface IProgrammeService
    {
        Task<ProgrammeResponse> CreateAsync(CreateProgrammeRequest request, CancellationToken cancellationToken);

        Task<ProgrammePaginationResponse> GetAllAsync(
            PageQuery pageQuery, int? departmentId, CancellationToken cancellationToken = default);

        Task<ProgrammeReadResponse> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task<ProgrammeResponse> UpdateAsync(int id, UpdateProgrammeRequest request, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    }
}
