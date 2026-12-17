using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Attendances;

public sealed class AttendanceRegisterRepository(SchoolDbContext context) : IAttendanceRegisterRepository
{
    private sealed class RegisterRow
    {
        public int StudentId { get; init; }
        public required string StudentName { get; init; }
        public required string MatricNumber { get; init; }
        public bool Expected { get; init; }
        public Attendance? Mark { get; init; }
    }

    private static readonly PageSorting<RegisterRow> Sorting = new(
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["studentName"] = row => row.StudentName,
            ["studentId"] = row => row.StudentId,
            ["matricNumber"] = row => row.MatricNumber,
            ["status"] = row => row.Mark == null ? null : row.Mark.Status,
        }, row => row.StudentId);

    public async Task<T> InSessionTransactionAsync<T>(int sessionId, Func<Task<T>> operation, CancellationToken ct)
    {
        await using var transaction = await AttendanceDatabaseLocks.BeginSessionAsync(context, sessionId, ct)
            ?? throw new InvalidOperationException("Attendance registers require the SQL Server attendance schema.");
        var result = await operation();
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<AttendanceRegisterSession?> GetSessionAsync(int sessionId, CancellationToken ct)
    {
        var session = await context.ClassSessions.AsNoTracking()
            .Where(row => row.Id == sessionId)
            .Select(row => new
            {
                row.Id, row.Topic, row.CourseOfferingId, row.StartTime, row.EndTime,
                row.CourseOffering.Course.Code, row.CourseOffering.Course.Name,
                TeacherName = row.CourseOffering.Teacher.User.FirstName + " " + row.CourseOffering.Teacher.User.LastName,
                TeacherUserId = row.CourseOffering.Teacher.UserId,
                row.CourseOffering.SemesterId, SemesterName = row.CourseOffering.Semester.Name
            })
            .SingleOrDefaultAsync(ct);

        return session is null ? null : new AttendanceRegisterSession(
            new AttendanceSessionHeader(session.Id, session.Topic, session.CourseOfferingId, session.Code, session.Name,
                session.TeacherName, session.SemesterId, session.SemesterName,
                DateTime.SpecifyKind(session.StartTime, DateTimeKind.Utc),
                DateTime.SpecifyKind(session.EndTime, DateTimeKind.Utc)),
            session.TeacherUserId);
    }

    public async Task<AttendanceRosterScope> PrepareRosterAsync(AttendanceSessionHeader session, CancellationToken ct)
    {
        var frozen = await context.Set<SessionAttendanceRoster>().AsNoTracking()
            .SingleOrDefaultAsync(row => row.ClassSessionId == session.Id, ct);
        if (frozen is not null)
            return new(AttendanceRosterState.Verified, DateTime.SpecifyKind(frozen.EligibilityInstantUtc, DateTimeKind.Utc));

        var cutover = await context.Set<AttendanceRosterCutover>().AsNoTracking().SingleAsync(row => row.Id == 1, ct);
        if (session.StartTime < cutover.EffectiveFromUtc)
            return new(AttendanceRosterState.Unknown, session.StartTime);

        await AttendanceDatabaseLocks.LockEligibilityHistoryAsync(context, ct);
        var now = await context.Database.SqlQueryRaw<DateTime>("SELECT SYSUTCDATETIME() AS [Value]").SingleAsync(ct);
        if (session.StartTime > now)
            return new(AttendanceRosterState.Provisional, session.StartTime);

        // Later transitions must be strictly after an instant that has already been certified.
        var captureFloor = session.StartTime.AddTicks(1);
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE [AttendanceRosterCutovers] SET [CaptureFloorUtc] = {captureFloor}
            WHERE [Id] = 1 AND [CaptureFloorUtc] < {captureFloor};
            """, ct);

        // Freeze both the eligibility instant and the members, including an empty roster.
        context.Add(new SessionAttendanceRoster
        {
            ClassSessionId = session.Id,
            EligibilityInstantUtc = session.StartTime
        });
        await context.SaveChangesAsync(ct);
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO [SessionAttendanceMembers] ([ClassSessionId], [StudentId])
            SELECT {session.Id}, [StudentId]
            FROM [EnrollmentEligibilityPeriods]
            WHERE [CourseOfferingId] = {session.CourseOfferingId}
              AND [EffectiveFromUtc] <= {session.StartTime}
              AND ([EffectiveToUtc] IS NULL OR [EffectiveToUtc] > {session.StartTime});
            """, ct);
        return new(AttendanceRosterState.Verified, session.StartTime);
    }

    public async Task<AttendanceRegisterPage> ReadRegisterAsync(
        AttendanceSessionHeader session, AttendanceRosterScope roster, PageQuery page, string? searchTerm,
        string? markStatus, CancellationToken ct)
    {
        var marks = context.Attendances.AsNoTracking().Where(mark => mark.ClassSessionId == session.Id);
        var expected = roster.State == AttendanceRosterState.Verified
            ? context.Set<SessionAttendanceMember>().Where(member => member.ClassSessionId == session.Id)
                .Select(member => member.StudentId)
            : AttendanceEligibilityQueries.AtScheduledStart(context, context.ClassSessions
                    .Where(row => row.Id == session.Id && roster.State == AttendanceRosterState.Provisional))
                .Select(member => member.StudentId);

        var query = from student in context.Students.AsNoTracking()
                    join savedMark in marks on student.Id equals savedMark.StudentId into studentMarks
                    from mark in studentMarks.DefaultIfEmpty()
                    let isExpected = expected.Contains(student.Id)
                    where isExpected || mark != null
                    select new RegisterRow
                    {
                        StudentId = student.Id,
                        StudentName = student.User.FirstName + " " + student.User.LastName,
                        MatricNumber = student.MatricNumber,
                        Expected = isExpected,
                        Mark = mark
                    };

        var recorded = await marks.CountAsync(ct);
        AttendanceRegisterTotals totals = new(null, recorded, null, null, null, null, null, null);
        if (roster.State != AttendanceRosterState.Unknown)
        {
            var expectedCount = await expected.CountAsync(ct);
            var statusTotals = await marks.Where(mark => expected.Contains(mark.StudentId))
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Marked = group.Count(),
                    Present = group.Count(mark => mark.Status == "Present"),
                    Absent = group.Count(mark => mark.Status == "Absent"),
                    Late = group.Count(mark => mark.Status == "Late")
                })
                .SingleOrDefaultAsync(ct);
            var marked = statusTotals?.Marked ?? 0;
            totals = new(expectedCount, recorded, marked, expectedCount - marked, recorded - marked,
                statusTotals?.Present ?? 0, statusTotals?.Absent ?? 0, statusTotals?.Late ?? 0);
        }

        if (searchTerm is not null)
            query = query.Where(row => row.StudentName.ToUpper().Contains(searchTerm) ||
                row.MatricNumber.ToUpper().Contains(searchTerm));
        if (markStatus == "Unmarked")
            query = query.Where(row => roster.State == AttendanceRosterState.Verified && row.Expected && row.Mark == null);
        else if (markStatus is not null)
            query = query.Where(row => row.Mark != null && row.Mark.Status == markStatus);

        var (rows, count) = await Sorting.ReadAsync(query, page, "studentName", ct);
        var students = rows.Select(row => new AttendanceRegisterStudent(
            row.StudentId, row.StudentName, row.MatricNumber,
            roster.State == AttendanceRosterState.Unknown ? "unknown" : row.Expected ? "expected" : "outsideRoster",
            row.Mark is null ? null : new AttendanceRegisterMark(row.Mark.Id, row.Mark.Status, row.Mark.RowVersion)))
            .ToArray();
        return new(students, count, totals);
    }

    public Task<AttendanceSaveReceipt?> GetReceiptAsync(int sessionId, int userId, string key, CancellationToken ct) =>
        context.Set<AttendanceSaveReceipt>().AsNoTracking()
            .SingleOrDefaultAsync(receipt => receipt.ClassSessionId == sessionId && receipt.UserId == userId && receipt.Key == key, ct);

    public async Task<HashSet<int>> GetExpectedStudentIdsAsync(int sessionId, int[] studentIds, CancellationToken ct) =>
        (await context.Set<SessionAttendanceMember>()
            .Where(member => member.ClassSessionId == sessionId && studentIds.Contains(member.StudentId))
            .Select(member => member.StudentId).ToListAsync(ct)).ToHashSet();

    public Task<Dictionary<int, Attendance>> GetMarksAsync(int sessionId, int[] studentIds, CancellationToken ct) =>
        context.Attendances.Where(mark => mark.ClassSessionId == sessionId && studentIds.Contains(mark.StudentId))
            .ToDictionaryAsync(mark => mark.StudentId, ct);

    public void AddMark(Attendance mark) => context.Attendances.Add(mark);

    public void ChangeMark(Attendance mark, string status)
    {
        mark.Status = status;
        context.Entry(mark).Property(row => row.Status).IsModified = true;
    }

    public void AddReceipt(AttendanceSaveReceipt receipt) => context.Add(receipt);

    public async Task SaveChangesAsync(CancellationToken ct) => await context.SaveChangesAsync(ct);
}
