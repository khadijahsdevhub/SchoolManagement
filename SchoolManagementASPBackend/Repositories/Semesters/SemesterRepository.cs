
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Semesters
{
    public class SemesterRepository : ISemesterRepository
    {
        private readonly SchoolDbContext _context;

        public SemesterRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<Semester> CreateAsync(Semester semester)
        {
            _context.Semesters.Add(semester);
            await _context.SaveChangesAsync();

            return await _context.Semesters
                .Include(s => s.AcademicSession)
                .FirstAsync(s => s.Id == semester.Id);
        }

        public async Task<List<Semester>> GetAllAsync()
        {
            return await _context.Semesters
                .AsNoTracking()
                .Include(s => s.AcademicSession)
                .OrderBy(s => s.StartDate)
                .ToListAsync();
        }

        public async Task<Semester?> GetByIdAsync(int id)
        {
            return await _context.Semesters
                .Include(s => s.AcademicSession)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<bool> ExistsByNameAsync(
            int academicSessionId,
            string name,
            int? excludeSemesterId = null)
        {
            return await _context.Semesters.AnyAsync(s =>
                s.AcademicSessionId == academicSessionId &&
                s.Name == name &&
                (!excludeSemesterId.HasValue ||
                 s.Id != excludeSemesterId.Value));
        }

        public async Task<AcademicSession?> GetAcademicSessionByIdAsync(
            int academicSessionId)
        {
            return await _context.AcademicSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    a => a.Id == academicSessionId);
        }

        public async Task<Semester> UpdateAsync(Semester semester)
        {
            await _context.SaveChangesAsync();

            return await _context.Semesters
                .Include(s => s.AcademicSession)
                .FirstAsync(s => s.Id == semester.Id);
        }

        public async Task<bool> DeleteAsync(Semester semester)
        {
            _context.Semesters.Remove(semester);

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> HasCourseOfferingsAsync(int semesterId)
        {
            return await _context.CourseOfferings
                .AnyAsync(c => c.SemesterId == semesterId);
        }

        public async Task<bool> AcademicSessionExistsAsync(
            int academicSessionId)
        {
            return await _context.AcademicSessions
                .AnyAsync(a => a.Id == academicSessionId);
        }
    }
}
