using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Programmes;

namespace SchoolManagementASPBackend.Repositories.Programmes
{
    public interface IProgrammeRepository
    {
        Task<Programme> CreateAsync(Programme programme, CancellationToken cancellationToken);

        Task<(List<ProgrammeReadResponse> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery, int? departmentId, CancellationToken cancellationToken);

        Task<ProgrammeReadResponse?> GetReadByIdAsync(int id, CancellationToken cancellationToken);

        Task<Programme?> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task UpdateAsync(Programme programme, CancellationToken cancellationToken);

        Task DeleteAsync(Programme programme, CancellationToken cancellationToken);

        Task<bool> CodeExistsAsync(string code, int? excludeProgrammeId, CancellationToken cancellationToken);


    }
}
