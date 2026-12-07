using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Students;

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

        private static readonly PageSorting<Attendance> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["studentId"] = x => x.StudentId,
                ["studentName"] = x => x.Student.User.FirstName + " " + x.Student.User.LastName,
                ["classSessionId"] = x => x.ClassSessionId,
                ["classTopic"] = x => x.ClassSession.Topic,
                ["classStartTime"] = x => x.ClassSession.StartTime,
                ["status"] = x => x.Status,
            },
            x => x.Id);

        public async Task<List<Attendance>> GetByClassSessionAsync(
            int classSessionId, CancellationToken ct)
        {
            return await AttendanceQuery()
                .AsNoTracking()
                .Where(a => a.ClassSessionId == classSessionId)
                .OrderBy(a => a.StudentId)
                .ToListAsync(ct);
        }

        public async Task<(List<Attendance> Items, int TotalCount)> GetByClassSessionPageAsync(
            PageQuery pageQuery,
            int classSessionId, CancellationToken ct)
        {
            var query = AttendanceQuery()
                .AsNoTracking()
                .Where(a => a.ClassSessionId == classSessionId);
            return await Sorting.ReadAsync(
                query, pageQuery, "studentId", ct);
        }

        public async Task<(List<Attendance> Items, int TotalCount)> GetByStudentAsync(
            PageQuery pageQuery,
            int studentId, CancellationToken ct)
        {
            var query = AttendanceQuery()
                .AsNoTracking()
                .Where(a => a.StudentId == studentId);
            return await Sorting.ReadAsync(
                query, pageQuery, "classStartTime", ct, defaultDescending: true);
        }

        public async Task<(List<Attendance> Items, int TotalCount, StudentAttendanceCounts StatusCounts)> GetStudentAttendanceAsync(
            int studentId, PageQuery pageQuery, int? academicSessionId, int? semesterId, int? courseId,
            CancellationToken cancellationToken)
        {
            var query = _context.Attendances.AsNoTracking().Where(a => a.StudentId == studentId);
            if (academicSessionId.HasValue)
                query = query.Where(a => a.ClassSession.CourseOffering.Semester.AcademicSessionId == academicSessionId.Value);
            if (semesterId.HasValue)
                query = query.Where(a => a.ClassSession.CourseOffering.SemesterId == semesterId.Value);
            if (courseId.HasValue)
                query = query.Where(a => a.ClassSession.CourseOffering.CourseId == courseId.Value);

            var (items, count) = await Sorting.ReadAsync(
                query.Include(a => a.ClassSession).ThenInclude(session => session.CourseOffering).ThenInclude(offering => offering.Course),
                pageQuery, "classStartTime", cancellationToken, defaultDescending: true);
            var counts = await query.GroupBy(a => a.Status)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);
            return (items, count, new StudentAttendanceCounts(
                counts.GetValueOrDefault("Present"),
                counts.GetValueOrDefault("Absent"),
                counts.GetValueOrDefault("Late")));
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
            await using var transaction = await AttendanceDatabaseLocks.BeginSessionAsync(_context, attendance.ClassSessionId, ct);
            await _context.Attendances.AddAsync(attendance, ct);
            await _context.SaveChangesAsync(ct);
            if (transaction is not null)
                await transaction.CommitAsync(ct);
        }

        public async Task AddRangeAsync(
            List<Attendance> attendances, CancellationToken ct)
        {
            await using var transaction = await AttendanceDatabaseLocks.BeginSessionAsync(_context, attendances[0].ClassSessionId, ct);
            await _context.Attendances.AddRangeAsync(attendances, ct);
            await _context.SaveChangesAsync(ct);
            if (transaction is not null)
                await transaction.CommitAsync(ct);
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

        public async Task UpdateStatusAsync(Attendance attendance, string status, CancellationToken ct)
        {
            await using var transaction = await AttendanceDatabaseLocks.BeginSessionAsync(_context, attendance.ClassSessionId, ct);
            attendance.Status = status;
            _context.Entry(attendance).Property(row => row.Status).IsModified = true;
            await _context.SaveChangesAsync(ct);
            if (transaction is not null)
                await transaction.CommitAsync(ct);
        }
    }
}
