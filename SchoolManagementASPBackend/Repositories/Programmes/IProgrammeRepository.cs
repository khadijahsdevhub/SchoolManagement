using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Programmes
{
    public interface IProgrammeRepository
    {
        Task<Programme> CreateAsync(Programme programme, CancellationToken cancellationToken);

        Task<(List<Programme> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken);

        Task<Programme?> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task UpdateAsync(Programme programme, CancellationToken cancellationToken);

        Task DeleteAsync(Programme programme, CancellationToken cancellationToken);

        Task<bool> CodeExistsAsync(string code, int? excludeProgrammeId, CancellationToken cancellationToken);


    }
}
