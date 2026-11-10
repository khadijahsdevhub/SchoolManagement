
using Microsoft.EntityFrameworkCore;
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

        public async Task<List<Faculty>> GetAllAsync(
            CancellationToken cancellationToken)
        {
            return await _context.Faculties
                .AsNoTracking()
                .OrderBy(f => f.Name)
                .ToListAsync(cancellationToken);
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
