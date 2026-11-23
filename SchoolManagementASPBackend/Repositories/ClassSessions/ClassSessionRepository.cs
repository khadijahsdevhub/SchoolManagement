using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.ClassSessions
{
    public class ClassSessionRepository : IClassSessionRepository
    {
        private readonly SchoolDbContext _context;

        public ClassSessionRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<ClassSession> CreateAsync(
            ClassSession session,
            CancellationToken cancellationToken)
        {
            _context.ClassSessions.Add(session);
            await _context.SaveChangesAsync(cancellationToken);

            return (await GetByIdAsync(session.Id, cancellationToken))!;
        }

        public async Task<List<ClassSession>> GetAllAsync(
            int? courseOfferingId,
            DateTime? from,
            DateTime? to,
            CancellationToken cancellationToken)
        {
            var query = _context.ClassSessions
                .AsNoTracking()
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Course)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Teacher)
                        .ThenInclude(t => t.User)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Semester)
                .AsQueryable();

            if (courseOfferingId.HasValue)
            {
                query = query.Where(
                    cs => cs.CourseOfferingId == courseOfferingId.Value);
            }

            if (from.HasValue)
            {
                query = query.Where(cs => cs.EndTime > from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(cs => cs.StartTime < to.Value);
            }

            return await query
                .OrderBy(cs => cs.StartTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<ClassSession?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return await _context.ClassSessions
                .AsNoTracking()
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Course)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Teacher)
                        .ThenInclude(t => t.User)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Semester)
                .FirstOrDefaultAsync(
                    cs => cs.Id == id,
                    cancellationToken);
        }

        public async Task<ClassSession> UpdateAsync(
            ClassSession session,
            CancellationToken cancellationToken)
        {
            _context.ClassSessions.Update(session);
            await _context.SaveChangesAsync(cancellationToken);

            return (await GetByIdAsync(session.Id, cancellationToken))!;
        }

        public async Task DeleteAsync(
            ClassSession session,
            CancellationToken cancellationToken)
        {
            _context.ClassSessions.Remove(session);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> CourseOfferingExistsAsync(
            int courseOfferingId,
            CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .AnyAsync(
                    co => co.Id == courseOfferingId,
                    cancellationToken);
        }

        public async Task<int?> GetTeacherIdAsync(
            int courseOfferingId,
            CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .Where(co => co.Id == courseOfferingId)
                .Select(co => (int?)co.TeacherId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> HasSchedulingConflictAsync(
            int teacherId,
            DateTime startTime,
            DateTime endTime,
            int? excludeSessionId,
            CancellationToken cancellationToken)
        {
            return await _context.ClassSessions.AnyAsync(
                cs =>
                    cs.CourseOffering.TeacherId == teacherId &&
                    cs.StartTime < endTime &&
                    cs.EndTime > startTime &&
                    (!excludeSessionId.HasValue ||
                     cs.Id != excludeSessionId.Value),
                cancellationToken);
        }

        public async Task<bool> HasAttendancesAsync(
            int sessionId,
            CancellationToken cancellationToken)
        {
            return await _context.Attendances.AnyAsync(
                a => a.ClassSessionId == sessionId,
                cancellationToken);
        }

        public async Task<bool> IsStudentEnrolledAsync(
            int userId,
            int courseOfferingId,
            CancellationToken cancellationToken)
        {
            return await _context.Enrollments.AnyAsync(
                e => e.Student.UserId == userId &&
                     e.CourseOfferingId == courseOfferingId,
                cancellationToken);
        }

        public async Task<bool> IsAssignedTeacherAsync(
    int courseOfferingId,
    int userId,
    CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .AnyAsync(
                    co => co.Id == courseOfferingId &&
                          co.Teacher.UserId == userId,
                    cancellationToken);
        }
    }
}