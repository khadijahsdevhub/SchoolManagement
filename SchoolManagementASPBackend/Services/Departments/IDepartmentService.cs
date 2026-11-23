
using SchoolManagementASPBackend.DTOs.Departments;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Departments
{
    public interface IDepartmentService
    {
        Task<DepartmentResponse> CreateAsync(
            CreateDepartmentRequest request,
            CancellationToken cancellationToken = default);

        Task<DepartmentPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            CancellationToken cancellationToken = default);

        Task<DepartmentResponse> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<DepartmentResponse>> GetByFacultyIdAsync(
            int facultyId,
            CancellationToken cancellationToken = default);

        Task<DepartmentResponse> UpdateAsync(
            int id,
            UpdateDepartmentRequest request,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            int id,
            CancellationToken cancellationToken = default);
    }
}
