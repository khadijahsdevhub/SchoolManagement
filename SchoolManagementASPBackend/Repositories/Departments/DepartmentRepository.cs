using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Exceptions;
using System.Linq.Expressions;
using SchoolManagementASPBackend.DTOs.Departments;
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

        private static readonly Dictionary<string, Expression<Func<DepartmentDirectoryItemResponse, object?>>> DirectorySortFields =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["name"] = x => x.Name,
                ["code"] = x => x.Code,
                ["facultyId"] = x => x.FacultyId,
                ["facultyName"] = x => x.FacultyName,
            };

        private static readonly PageSorting<DepartmentDirectoryItemResponse> DirectorySorting =
            new(DirectorySortFields, x => x.Id);

        private static readonly PageSorting<DepartmentDirectoryItemResponse> AdminDirectorySorting =
            new(new(DirectorySortFields, StringComparer.OrdinalIgnoreCase)
            {
                ["programmeCount"] = x => x.ProgrammeCount,
                ["courseCount"] = x => x.CourseCount,
                ["studentCount"] = x => x.StudentCount,
                ["teacherCount"] = x => x.TeacherCount,
            }, x => x.Id);

        public async Task<(List<DepartmentDirectoryItemResponse> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery, int? facultyId, int? courseId, bool includeCounts, CancellationToken cancellationToken)
        {
            var departments = _context.Departments.AsNoTracking();
            if (facultyId.HasValue)
                departments = departments.Where(d => d.FacultyId == facultyId.Value);
            if (courseId.HasValue)
                departments = departments.Where(d => d.Courses.Any(course => course.Id == courseId.Value));

            var query = departments.Select(d => new DepartmentDirectoryItemResponse
            {
                Id = d.Id,
                Name = d.Name,
                Code = d.Code,
                FacultyId = d.FacultyId,
                FacultyName = d.Faculty.Name,
                ProgrammeCount = includeCounts ? d.Programmes.Count : null,
                CourseCount = includeCounts ? d.Courses.Count : null,
                StudentCount = includeCounts ? d.Programmes.SelectMany(p => p.Students).Count() : null,
                TeacherCount = includeCounts ? d.Teachers.Count : null
            });

            var sorting = includeCounts ? AdminDirectorySorting : DirectorySorting;
            return await sorting.ReadAsync(
                query, pageQuery, "name", cancellationToken);
        }

        public Task<List<DepartmentOverviewProjection>> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken)
        {
            var faculties = _context.Faculties.AsNoTracking();
            if (facultyIds.Length > 0)
                faculties = faculties.Where(faculty => facultyIds.Contains(faculty.Id));

            return faculties.Select(faculty => new DepartmentOverviewProjection(
                    faculty.Id,
                    faculty.Name,
                    faculty.Departments.Select(department => new DepartmentOverviewCounts(
                        department.Id,
                        department.Name,
                        department.Programmes.Count,
                        department.Programmes.SelectMany(programme => programme.Students).Count(),
                        department.Teachers.Count)).ToList()))
                .ToListAsync(cancellationToken);
        }

        public async Task<DepartmentDetailsResponse?> GetDetailsByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.Departments
                .AsNoTracking()
                .Where(d => d.Id == id)
                .Select(d => new DepartmentDetailsResponse
                {
                    Id = d.Id,
                    Name = d.Name,
                    Code = d.Code,
                    FacultyId = d.FacultyId,
                    FacultyName = d.Faculty.Name,
                    CourseCount = d.Courses.Count,
                    TeacherCount = d.Teachers.Count,
                    Programmes = d.Programmes
                        .OrderBy(p => p.Name)
                        .ThenBy(p => p.Id)
                        .Select(p => new DepartmentProgrammeResponse
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Code = p.Code,
                            StudyType = p.StudyType,
                            DegreeType = p.DegreeType,
                            DurationInYears = p.DurationInYears,
                            RequiredCreditUnits = p.RequiredCreditUnits,
                            StudentCount = p.Students.Count
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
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
