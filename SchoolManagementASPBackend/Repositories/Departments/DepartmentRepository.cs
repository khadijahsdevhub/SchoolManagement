using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Departments
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly SchoolDbContext _context;
        public DepartmentRepository(SchoolDbContext context)
        {
            _context = context;
        }
        // Implement the methods defined in IDepartmentRepository here

        public async Task<Department> CreateAsync(Department department, CancellationToken cancellationToken)
        {
            _context.Departments.Add(department);
            await _context.SaveChangesAsync(cancellationToken);

            return await _context.Departments
                .AsNoTracking()
                .Include(d => d.Faculty)
                .FirstAsync(
                    d => d.Id == department.Id,
                    cancellationToken);
        }

        private static readonly PageSorting<Department> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["name"] = x => x.Name,
                ["code"] = x => x.Code,
                ["facultyId"] = x => x.FacultyId,
                ["facultyName"] = x => x.Faculty.Name,
            },
            x => x.Id);

        public async Task<(List<Department> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken)
        {
            var query = _context.Departments
                .AsNoTracking()
                .Include(d => d.Faculty);
            return await Sorting.ReadAsync(
                query, pageQuery, "name", cancellationToken);
        }

        public async Task<Department?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.Departments
                .AsNoTracking()
                .Include(d => d.Faculty)
                .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        }

        public async Task<List<Department>> GetByFacultyIdAsync(int facultyId, CancellationToken cancellationToken)
        {
            return await _context.Departments
                .AsNoTracking()
                .Where(d => d.FacultyId == facultyId)
                .Include(d => d.Faculty)
                .OrderBy(d => d.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task UpdateAsync(Department department, CancellationToken cancellationToken)
        {
            var existing = await _context.Departments
                .FirstOrDefaultAsync(d => d.Id == department.Id, cancellationToken);
            if (existing == null)
            {
                throw new ResourceNotFoundException($"Department with ID {department.Id} not found.");
            }
            existing.Name = department.Name;
            existing.Code = department.Code;
            existing.FacultyId = department.FacultyId;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Department department, CancellationToken cancellationToken)
        {
            var existing = await _context.Departments
                .FirstOrDefaultAsync(d => d.Id == department.Id, cancellationToken);
            if (existing == null)
            {
                throw new InvalidOperationException($"Department with ID {department.Id} not found.");
            }
            _context.Departments.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> CodeExistsAsync(string code, int? excludeDepartmentId, CancellationToken cancellationToken)
        {
            return await _context.Departments
                .AsNoTracking()
                .AnyAsync(d => d.Code == code && (!excludeDepartmentId.HasValue || d.Id != excludeDepartmentId.Value), cancellationToken);
        }

        public async Task<bool> FacultyExistsAsync(int facultyId, CancellationToken cancellationToken)
        {
            return await _context.Faculties
                .AsNoTracking()
                .AnyAsync(f => f.Id == facultyId, cancellationToken);
        }

        public async Task<bool> HasAcademicRecordsAsync( int departmentId, CancellationToken cancellationToken)
        {
            return await _context.Departments
                .AsNoTracking()
                .AnyAsync(
                    d => d.Id == departmentId &&
                        (d.Programmes.Any() ||
                         d.Courses.Any() ||
                         d.Teachers.Any()),
                    cancellationToken);
        }


    }
}
