using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.AcademicSessions
{
    public class AcademicSessionRepository : IAcademicSessionRepository
    {
        private readonly SchoolDbContext _context;

        public AcademicSessionRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<AcademicSession> CreateAsync(
            AcademicSession academicSession)
        {
            await _context.AcademicSessions.AddAsync(academicSession);
            await _context.SaveChangesAsync();

            return academicSession;
        }

        private static readonly PageSorting<AcademicSession> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["name"] = x => x.Name,
                ["startDate"] = x => x.StartDate,
                ["endDate"] = x => x.EndDate,
            },
            x => x.Id);

        public async Task<(List<AcademicSession> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken)
        {
            var query = _context.AcademicSessions;
            return await Sorting.ReadAsync(
                query, pageQuery, "startDate", cancellationToken);
        }

        public async Task<AcademicSession?> GetByIdAsync(int id)
        {
            return await _context.AcademicSessions
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<AcademicSession?> GetByNameAsync(string name)
        {
            return await _context.AcademicSessions
                .FirstOrDefaultAsync(a => a.Name == name);
        }

        public async Task<AcademicSession> UpdateAsync(
            AcademicSession academicSession)
        {
            await _context.SaveChangesAsync();

            return academicSession;
        }

        public async Task<bool> DeleteAsync(
            AcademicSession academicSession)
        {
            _context.AcademicSessions.Remove(academicSession);

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> HasSemestersAsync(int academicSessionId)
        {
            return await _context.Semesters
                .AnyAsync(s => s.AcademicSessionId == academicSessionId);
        }
    }
}