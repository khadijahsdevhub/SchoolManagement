using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Attendances
{
    public class AttendanceRepository : IAttendanceRepository
    {
        private readonly SchoolDbContext _context;

        public AttendanceRepository(SchoolDbContext context)
        {
            _context = context;
        }

        private IQueryable<Attendance> AttendanceQuery()
        {
            return _context.Attendances
                .Include(a => a.Student)
                    .ThenInclude(s => s.User)
                .Include(a => a.ClassSession);
        }

        public async Task<ClassSession?> GetClassSessionAsync(
            int id, CancellationToken ct)
        {
            return await _context.ClassSessions
                .Include(cs => cs.CourseOffering)
                .FirstOrDefaultAsync(cs => cs.Id == id, ct);
        }

        public async Task<Student?> GetStudentAsync(
            int id, CancellationToken ct)
        {
            return await _context.Students
                .FirstOrDefaultAsync(s => s.Id == id, ct);
        }

        public async Task<int?> GetTeacherIdByUserIdAsync(
            int userId, CancellationToken ct)
        {
            return await _context.Teachers
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<int?> GetStudentIdByUserIdAsync(
            int userId, CancellationToken ct)
        {
            return await _context.Students
                .Where(s => s.UserId == userId)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<bool> IsEnrolledAsync(
            int studentId,
            int courseOfferingId,
            CancellationToken ct)
        {
            return await _context.Enrollments
                .AnyAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseOfferingId == courseOfferingId,
                    ct);
        }

        public async Task<Attendance?> GetByIdAsync(
            int id, CancellationToken ct)
        {
            return await AttendanceQuery()
                .FirstOrDefaultAsync(a => a.Id == id, ct);
        }

        public async Task<Attendance?> GetByStudentAndSessionAsync(
            int studentId,
            int classSessionId,
            CancellationToken ct)
        {
            return await AttendanceQuery()
                .FirstOrDefaultAsync(a =>
                    a.StudentId == studentId &&
                    a.ClassSessionId == classSessionId, ct);
        }

        public async Task<List<Attendance>> GetByClassSessionAsync(
            int classSessionId, CancellationToken ct)
        {
            return await AttendanceQuery()
                .AsNoTracking()
                .Where(a => a.ClassSessionId == classSessionId)
                .OrderBy(a => a.StudentId)
                .ToListAsync(ct);
        }

        public async Task<List<Attendance>> GetByStudentAsync(
            int studentId, CancellationToken ct)
        {
            return await AttendanceQuery()
                .AsNoTracking()
                .Where(a => a.StudentId == studentId)
                .OrderByDescending(a => a.ClassSession.StartTime)
                .ToListAsync(ct);
        }

        public async Task<List<Attendance>> GetByStudentAndOfferingAsync(
            int studentId,
            int courseOfferingId,
            CancellationToken ct)
        {
            return await AttendanceQuery()
                .AsNoTracking()
                .Where(a =>
                    a.StudentId == studentId &&
                    a.ClassSession.CourseOfferingId == courseOfferingId)
                .ToListAsync(ct);
        }

        public async Task<int> CountSessionsAsync(
            int courseOfferingId, CancellationToken ct)
        {
            return await _context.ClassSessions
                .CountAsync(cs =>
                    cs.CourseOfferingId == courseOfferingId, ct);
        }

        public async Task AddAsync(
            Attendance attendance, CancellationToken ct)
        {
            await _context.Attendances.AddAsync(attendance, ct);
            await _context.SaveChangesAsync(ct);
        }

        public async Task AddRangeAsync(
            List<Attendance> attendances, CancellationToken ct)
        {
            await _context.Attendances.AddRangeAsync(attendances, ct);
            await _context.SaveChangesAsync(ct);
        }

        public async Task<bool> IsAssignedTeacherAsync(
    int userId,
    int courseOfferingId,
    CancellationToken ct)
        {
            return await _context.CourseOfferings
                .AnyAsync(co =>
                    co.Id == courseOfferingId &&
                    co.Teacher.UserId == userId,
                    ct);
        }

        public async Task SaveChangesAsync(CancellationToken ct)
        {
            await _context.SaveChangesAsync(ct);
        }
    }
}