using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Faculties
{
    public interface IFacultyRepository
    {
        Task<Faculty> CreateFacultyAsync(
            Faculty faculty,
            CancellationToken cancellationToken);

        Task<List<Faculty>> GetAllAsync(
            CancellationToken cancellationToken);

        Task<Faculty?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken);

        Task UpdateAsync(
            Faculty faculty,
            CancellationToken cancellationToken);

        Task DeleteAsync(
            Faculty faculty,
            CancellationToken cancellationToken);

        Task<bool> CodeExistsAsync(
            string code,
            int? excludeFacultyId,
            CancellationToken cancellationToken);

        Task<bool> HasDepartmentsAsync(
            int facultyId,
            CancellationToken cancellationToken);
    }
}
