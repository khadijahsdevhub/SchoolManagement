using SchoolManagementASPBackend.DTOs.Faculties;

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

        Task<FacultyResponse> GetByIdAsync(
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
