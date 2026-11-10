using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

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

        public async Task<List<AcademicSession>> GetAllAsync()
        {
            return await _context.AcademicSessions
                .OrderBy(a => a.StartDate)
                .ToListAsync();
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