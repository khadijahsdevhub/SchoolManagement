
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;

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

        private static readonly PageSorting<Semester> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["name"] = x => x.Name,
                ["startDate"] = x => x.StartDate,
                ["endDate"] = x => x.EndDate,
                ["enrollmentStartDate"] = x => x.EnrollmentStartDate,
                ["enrollmentEndDate"] = x => x.EnrollmentEndDate,
                ["academicSessionId"] = x => x.AcademicSessionId,
                ["academicSessionName"] = x => x.AcademicSession.Name,
            },
            x => x.Id);

        public async Task<(List<Semester> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? academicSessionId = null)
        {
            IQueryable<Semester> query = _context.Semesters
                .AsNoTracking()
                .Include(s => s.AcademicSession);
            if (academicSessionId.HasValue)
                query = query.Where(semester => semester.AcademicSessionId == academicSessionId.Value);
            return await Sorting.ReadAsync(
                query, pageQuery, "startDate", cancellationToken);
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
