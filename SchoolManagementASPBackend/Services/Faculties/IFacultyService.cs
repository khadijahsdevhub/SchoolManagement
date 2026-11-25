using SchoolManagementASPBackend.DTOs.Faculties;

using SchoolManagementASPBackend.DTOs.Overview;

namespace SchoolManagementASPBackend.Services.Faculties
{
    public interface IFacultyService
    {
        Task<FacultyResponse> CreateAsync(
            CreateFacultyRequest request,
            CancellationToken cancellationToken = default);

        Task<FacultyPaginationResponse> GetAllAsync(
            FacultyQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<FacultyOverviewResponse> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken);

        Task<FacultyResponse> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<FacultyDetailsResponse> GetDetailsByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<FacultyResponse> UpdateAsync(
            int id,
            UpdateFacultyRequest request,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            int id,
            CancellationToken cancellationToken = default);
    }
}
