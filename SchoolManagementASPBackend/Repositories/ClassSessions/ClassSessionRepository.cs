using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.ClassSessions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.Attendances;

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

        private static readonly PageSorting<ClassSession> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["topic"] = x => x.Topic,
                ["startTime"] = x => x.StartTime,
                ["endTime"] = x => x.EndTime,
                ["courseOfferingId"] = x => x.CourseOfferingId,
                ["courseName"] = x => x.CourseOffering.Course.Name,
                ["teacherName"] = x => x.CourseOffering.Teacher.User.FirstName + " " + x.CourseOffering.Teacher.User.LastName,
                ["semesterName"] = x => x.CourseOffering.Semester.Name,
            },
            x => x.Id);

        public async Task<(List<ClassSession> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery,
            int? courseOfferingId,
            int? semesterId,
            DateTime? from,
            DateTime? to,
            bool isAdmin,
            bool canViewAsTeacher,
            bool canViewAsStudent,
            int userId,
            CancellationToken cancellationToken)
        {
            var query = ApplyScope(courseOfferingId, semesterId)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Course)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Teacher)
                        .ThenInclude(t => t.User)
                .Include(cs => cs.CourseOffering)
                    .ThenInclude(co => co.Semester)
                .AsQueryable();

            if (from.HasValue)
            {
                query = query.Where(cs => cs.EndTime > from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(cs => cs.StartTime < to.Value);
            }

            if (!isAdmin)
            {
                query = query.Where(cs =>
                    (canViewAsTeacher && cs.CourseOffering.Teacher.UserId == userId) ||
                    (canViewAsStudent && cs.CourseOffering.Enrollments.Any(e => e.Student.UserId == userId)));
            }

            return await Sorting.ReadAsync(query, pageQuery, "startTime", cancellationToken);
        }

        public async Task<ClassSessionOverviewResponse> GetOverviewAsync(
            ClassSessionOverviewScope scope, DateTime asOfUtc, CancellationToken cancellationToken)
        {
            var sessions = ApplyScope(scope.CourseOfferingId, scope.SemesterId);
            var totals = await sessions.GroupBy(_ => 1)
                .Select(group => new ClassSessionOverviewTotals(
                    group.Count(session => session.StartTime > asOfUtc),
                    group.Count(session => session.StartTime <= asOfUtc && session.EndTime > asOfUtc),
                    group.Count(session => session.EndTime <= asOfUtc)))
                .SingleOrDefaultAsync(cancellationToken) ?? new ClassSessionOverviewTotals(0, 0, 0);

            var upcoming = await sessions.Where(session => session.StartTime > asOfUtc)
                .OrderBy(session => session.StartTime).ThenBy(session => session.Id)
                .Take(10)
                .Select(session => new
                {
                    session.Id, session.Topic, session.CourseOfferingId,
                    session.CourseOffering.Course.Code, session.CourseOffering.Course.Name,
                    TeacherName = session.CourseOffering.Teacher.User.FirstName + " " + session.CourseOffering.Teacher.User.LastName,
                    session.CourseOffering.SemesterId, SemesterName = session.CourseOffering.Semester.Name,
                    session.StartTime, session.EndTime
                })
                .ToListAsync(cancellationToken);

            var agenda = upcoming.Select(session => new ClassSessionAgendaItem(
                session.Id, session.Topic, session.CourseOfferingId, session.Code, session.Name,
                session.TeacherName, session.SemesterId, session.SemesterName,
                DateTime.SpecifyKind(session.StartTime, DateTimeKind.Utc),
                DateTime.SpecifyKind(session.EndTime, DateTimeKind.Utc))).ToArray();
            return new ClassSessionOverviewResponse(scope, asOfUtc, totals, agenda);
        }

        private IQueryable<ClassSession> ApplyScope(int? courseOfferingId, int? semesterId)
        {
            var query = _context.ClassSessions.AsNoTracking();
            if (courseOfferingId is int offering)
                query = query.Where(session => session.CourseOfferingId == offering);
            if (semesterId is int semester)
                query = query.Where(session => session.CourseOffering.SemesterId == semester);
            return query;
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
            await using var transaction = await AttendanceDatabaseLocks.BeginSessionAsync(_context, session.Id, cancellationToken);
            var current = await _context.ClassSessions.SingleOrDefaultAsync(row => row.Id == session.Id, cancellationToken)
                ?? throw new ResourceNotFoundException("Class session not found.");
            var offeringChanged = current.CourseOfferingId != session.CourseOfferingId;
            if ((current.StartTime != session.StartTime || offeringChanged) &&
                await _context.Set<SessionAttendanceRoster>()
                    .AnyAsync(roster => roster.ClassSessionId == session.Id, cancellationToken))
                throw new InvalidOperationException("The start time and offering are fixed once the attendance roster is verified.");
            if (offeringChanged && await HasAttendancesAsync(session.Id, cancellationToken))
                throw new ArgumentException("Cannot change the Course Offering of a session with attendance.");
            if (current.StartTime < session.StartTime &&
                await _context.Set<AttendanceRosterCutover>().AnyAsync(cutover =>
                    cutover.Id == 1 && current.StartTime < cutover.EffectiveFromUtc &&
                    session.StartTime >= cutover.EffectiveFromUtc, cancellationToken))
                throw new InvalidOperationException("A pre-cutover session cannot be rescheduled across the attendance cutover.");

            current.Topic = session.Topic;
            current.Description = session.Description;
            current.StartTime = session.StartTime;
            current.EndTime = session.EndTime;
            current.CourseOfferingId = session.CourseOfferingId;
            await _context.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
            return (await GetByIdAsync(session.Id, cancellationToken))!;
        }

        public async Task DeleteAsync(
            ClassSession session,
            CancellationToken cancellationToken)
        {
            await using var transaction = await AttendanceDatabaseLocks.BeginSessionAsync(_context, session.Id, cancellationToken);
            if (await _context.Set<SessionAttendanceRoster>()
                .AnyAsync(roster => roster.ClassSessionId == session.Id, cancellationToken))
                throw new InvalidOperationException("A session with a verified attendance roster cannot be deleted.");
            if (await HasAttendancesAsync(session.Id, cancellationToken))
                throw new ArgumentException("Cannot delete a session with recorded attendance.");

            _context.ClassSessions.Remove(session);
            await _context.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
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
