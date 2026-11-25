
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.DTOs.Departments;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Departments
{
    public interface IDepartmentRepository
    {
        Task<Department> CreateAsync(
            Department department,
            CancellationToken cancellationToken);

        Task<(List<DepartmentDirectoryItemResponse> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery,
            int? facultyId,
            int? courseId,
            bool includeCounts,
            CancellationToken cancellationToken);

        Task<List<DepartmentOverviewProjection>> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken);

        Task<DepartmentDetailsResponse?> GetDetailsByIdAsync(int id, CancellationToken cancellationToken);

        Task<Department?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken);

        Task<List<Department>> GetByFacultyIdAsync(
            int facultyId,
            CancellationToken cancellationToken);

        Task UpdateAsync(
            Department department,
            CancellationToken cancellationToken);

        Task DeleteAsync(
            Department department,
            CancellationToken cancellationToken);

        Task<bool> CodeExistsAsync(
            string code,
            int? excludeDepartmentId,
            CancellationToken cancellationToken);

        Task<bool> FacultyExistsAsync(
            int facultyId,
            CancellationToken cancellationToken);

        Task<bool> HasAcademicRecordsAsync(
            int departmentId,
            CancellationToken cancellationToken);
    }
}
