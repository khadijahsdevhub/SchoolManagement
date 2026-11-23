
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Departments
{
    public interface IDepartmentRepository
    {
        Task<Department> CreateAsync(
            Department department,
            CancellationToken cancellationToken);

        Task<(List<Department> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery,
            CancellationToken cancellationToken);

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
