using SchoolManagementASPBackend.Models;

using SchoolManagementASPBackend.DTOs.Faculties;

namespace SchoolManagementASPBackend.Repositories.Faculties
{
    public interface IFacultyRepository
    {
        Task<Faculty> CreateFacultyAsync(
            Faculty faculty,
            CancellationToken cancellationToken);

        Task<(List<FacultyListItemResponse> Faculties, int TotalCount)> GetAllAsync(
            int page,
            int pageSize,
            string sortBy,
            bool sortDescending,
            CancellationToken cancellationToken);

        Task<List<FacultyListItemResponse>> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken);

        Task<Faculty?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken);

        Task<FacultyDetailsResponse?> GetDetailsByIdAsync(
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
