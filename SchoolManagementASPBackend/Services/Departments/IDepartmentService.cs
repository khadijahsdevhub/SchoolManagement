
using SchoolManagementASPBackend.DTOs.Departments;
using SchoolManagementASPBackend.Paging;

using SchoolManagementASPBackend.DTOs.Overview;

namespace SchoolManagementASPBackend.Services.Departments
{
    public interface IDepartmentService
    {
        Task<DepartmentResponse> CreateAsync(
            CreateDepartmentRequest request,
            CancellationToken cancellationToken = default);

        Task<DepartmentPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            int? facultyId,
            int? courseId,
            bool includeCounts,
            CancellationToken cancellationToken = default);

        Task<DepartmentDetailsResponse> GetDetailsByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<DepartmentOverviewResponse> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken);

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
