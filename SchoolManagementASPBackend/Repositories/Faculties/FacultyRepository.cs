
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Faculties;
using System.Linq.Expressions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Faculties;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Faculties
{
    public class FacultyRepository : IFacultyRepository
    {
        private readonly SchoolDbContext _context;

        public FacultyRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<Faculty> CreateFacultyAsync(
            Faculty faculty,
            CancellationToken cancellationToken)
        {
            _context.Faculties.Add(faculty);

            await _context.SaveChangesAsync(cancellationToken);

            return faculty;
        }

        private static readonly Expression<Func<Faculty, FacultyListItemResponse>> CountProjection =
            faculty => new FacultyListItemResponse
            {
                Id = faculty.Id,
                Name = faculty.Name,
                Code = faculty.Code,
                DepartmentCount = faculty.Departments.Count,
                TeacherCount = faculty.Departments.SelectMany(department => department.Teachers).Count(),
                StudentCount = faculty.Departments.SelectMany(department => department.Programmes)
                    .SelectMany(programme => programme.Students).Count()
            };

        public Task<List<FacultyListItemResponse>> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken)
        {
            var faculties = _context.Faculties.AsNoTracking();
            if (facultyIds.Length > 0)
                faculties = faculties.Where(faculty => facultyIds.Contains(faculty.Id));

            return faculties.OrderBy(faculty => faculty.Name).ThenBy(faculty => faculty.Id)
                .Select(CountProjection)
                .ToListAsync(cancellationToken);
        }

        public async Task<(List<FacultyListItemResponse> Faculties, int TotalCount)> GetAllAsync(
            int page,
            int pageSize,
            string sortBy,
            bool sortDescending,
            CancellationToken cancellationToken)
        {
            var totalCount = await _context.Faculties.CountAsync(cancellationToken);
            var offset = (page - 1L) * pageSize;
            if (offset >= totalCount)
                return (new List<FacultyListItemResponse>(), totalCount);

            var query = _context.Faculties
                .AsNoTracking()
                .Select(CountProjection);

            var ordered = (sortBy, sortDescending) switch
            {
                ("code", false) => query.OrderBy(f => f.Code),
                ("code", true) => query.OrderByDescending(f => f.Code),
                ("departmentcount", false) => query.OrderBy(f => f.DepartmentCount),
                ("departmentcount", true) => query.OrderByDescending(f => f.DepartmentCount),
                ("teachercount", false) => query.OrderBy(f => f.TeacherCount),
                ("teachercount", true) => query.OrderByDescending(f => f.TeacherCount),
                ("studentcount", false) => query.OrderBy(f => f.StudentCount),
                ("studentcount", true) => query.OrderByDescending(f => f.StudentCount),
                (_, true) => query.OrderByDescending(f => f.Name),
                _ => query.OrderBy(f => f.Name)
            };

            var faculties = await ordered
                .ThenBy(f => f.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (faculties, totalCount);
        }

        public async Task<FacultyDetailsResponse?> GetDetailsByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return await _context.Faculties
                .AsNoTracking()
                .Where(faculty => faculty.Id == id)
                .Select(faculty => new FacultyDetailsResponse
                {
                    Id = faculty.Id,
                    Name = faculty.Name,
                    Code = faculty.Code,
                    Departments = faculty.Departments
                        .OrderBy(department => department.Name)
                        .ThenBy(department => department.Id)
                        .Select(department => new FacultyDepartmentResponse
                        {
                            Id = department.Id,
                            Name = department.Name,
                            Code = department.Code,
                            ProgrammeCount = department.Programmes.Count,
                            StudentCount = department.Programmes.SelectMany(programme => programme.Students).Count(),
                            TeacherCount = department.Teachers.Count
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<Faculty?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return await _context.Faculties
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    f => f.Id == id,
                    cancellationToken);
        }

        public async Task UpdateAsync(
            Faculty faculty,
            CancellationToken cancellationToken)
        {
            var existing = await _context.Faculties
                .FirstOrDefaultAsync(
                    f => f.Id == faculty.Id,
                    cancellationToken);

            if (existing == null)
            {
                throw new InvalidOperationException(
                    $"Faculty with ID {faculty.Id} was not found.");
            }

            existing.Name = faculty.Name;
            existing.Code = faculty.Code;

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(
            Faculty faculty,
            CancellationToken cancellationToken)
        {
            _context.Faculties.Remove(faculty);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public Task<bool> CodeExistsAsync(
            string code,
            int? excludeFacultyId,
            CancellationToken cancellationToken)
        {
            var query = _context.Faculties
                .Where(f => f.Code == code);

            if (excludeFacultyId.HasValue)
            {
                query = query.Where(
                    f => f.Id != excludeFacultyId.Value);
            }

            return query.AnyAsync(cancellationToken);
        }

        public Task<bool> HasDepartmentsAsync(
            int facultyId,
            CancellationToken cancellationToken)
        {
            return _context.Departments
                .AnyAsync(
                    d => d.FacultyId == facultyId,
                    cancellationToken);
        }
    }
}
