using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Programmes
{
    public interface IProgrammeRepository
    {
        Task<Programme> CreateAsync(Programme programme, CancellationToken cancellationToken);

        Task<List<Programme>> GetAllAsync(CancellationToken cancellationToken);

        Task<Programme?> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task UpdateAsync(Programme programme, CancellationToken cancellationToken);

        Task DeleteAsync(Programme programme, CancellationToken cancellationToken);

        Task<bool> CodeExistsAsync(string code, int? excludeProgrammeId, CancellationToken cancellationToken);


    }
}
