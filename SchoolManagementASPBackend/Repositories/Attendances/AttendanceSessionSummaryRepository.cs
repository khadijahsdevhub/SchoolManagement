using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Attendances;

public sealed class AttendanceSessionSummaryRepository(SchoolDbContext context) : IAttendanceSessionSummaryRepository
{
    private const int RecentSessionLimit = 10;

    private sealed class SessionCounts
    {
        public int Id { get; init; }
        public required string Topic { get; init; }
        public int CourseOfferingId { get; init; }
        public required string CourseCode { get; init; }
        public required string CourseName { get; init; }
        public int SemesterId { get; init; }
        public required string SemesterName { get; init; }
        public DateTime StartTime { get; init; }
        public DateTime EndTime { get; init; }
        public bool Upcoming { get; init; }
        public int RecordedCount { get; init; }
        public int? ExpectedCount { get; init; }
        public int? MarkedCount { get; init; }
        public int Present { get; init; }
        public int PresentRateDenominator { get; init; }
    }

    private sealed class CoverageRow
    {
        public required SessionCounts Counts { get; init; }
        public AttendanceCoverage Coverage { get; init; }
    }

    public async Task<AttendanceSessionPage> ReadDirectoryAsync(
        AttendanceSessionScope scope, AttendanceCoverage? coverage, PageQuery pageQuery, CancellationToken ct)
    {
        var query = await BuildCoverageQueryAsync(scope, ct);
        if (coverage is { } state)
            query = query.Where(row => row.Coverage == state);

        // A sentinel outside the range of int counts keeps unknown values last in either direction.
        var unknownCount = pageQuery.RequestedDescending == true ? long.MinValue : long.MaxValue;
        var sorting = new PageSorting<CoverageRow>(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = row => row.Counts.Id,
                ["topic"] = row => row.Counts.Topic,
                ["courseCode"] = row => row.Counts.CourseCode,
                ["startTime"] = row => row.Counts.StartTime,
                ["endTime"] = row => row.Counts.EndTime,
                ["recordedCount"] = row => row.Counts.RecordedCount,
                ["markedCount"] = row => (long?)row.Counts.MarkedCount ?? unknownCount,
                ["expectedCount"] = row => (long?)row.Counts.ExpectedCount ?? unknownCount
            }, row => row.Counts.Id);

        var (rows, count) = await sorting.ReadAsync(query, pageQuery, "startTime", ct, defaultDescending: true);
        var response = new AttendanceSessionPage { Sessions = rows.Select(Map).ToArray() };
        response.SetPage(pageQuery, count);
        return response;
    }

    public async Task<AttendanceOverviewResponse> ReadOverviewAsync(AttendanceSessionScope scope, CancellationToken ct)
    {
        var query = await BuildCoverageQueryAsync(scope, ct);
        var aggregate = await query.GroupBy(_ => 1).Select(group => new
        {
            TotalSessions = group.Count(),
            SessionsWithMarks = group.Count(row => row.Counts.RecordedCount > 0),
            FullyMarked = group.Count(row => row.Coverage == AttendanceCoverage.FullyMarked),
            UnknownRoster = group.Count(row => row.Coverage == AttendanceCoverage.UnknownRoster),
            Upcoming = group.Count(row => row.Counts.Upcoming),
            Recorded = group.Sum(row => (long)row.Counts.RecordedCount),
            Expected = group.Sum(row => (long)(row.Counts.ExpectedCount ?? 0)),
            Marked = group.Sum(row => (long)(row.Counts.MarkedCount ?? 0)),
            Present = group.Sum(row => (long)row.Counts.Present),
            PresentRateDenominator = group.Sum(row => (long)row.Counts.PresentRateDenominator)
        }).SingleOrDefaultAsync(ct);
        var totals = aggregate is null
            ? new AttendanceOverviewTotals(0, 0, 0, 0, 0, 0, 0, 0, 0)
            : new AttendanceOverviewTotals(aggregate.TotalSessions, aggregate.SessionsWithMarks, aggregate.FullyMarked,
                aggregate.UnknownRoster, aggregate.Upcoming, aggregate.Recorded, aggregate.Expected,
                aggregate.Marked, aggregate.Expected - aggregate.Marked);

        var recent = await query.Where(row => !row.Counts.Upcoming)
            .OrderByDescending(row => row.Counts.StartTime).ThenBy(row => row.Counts.Id)
            .Take(RecentSessionLimit)
            .ToListAsync(ct);
        return new AttendanceOverviewResponse(scope, totals,
            Ratio(totals.VerifiedMarkedCount, totals.VerifiedExpectedCount),
            Ratio(aggregate?.Present ?? 0, aggregate?.PresentRateDenominator ?? 0), recent.Select(Map).ToArray());
    }

    private async Task<IQueryable<CoverageRow>> BuildCoverageQueryAsync(AttendanceSessionScope scope, CancellationToken ct)
    {
        var now = await context.Database.SqlQueryRaw<DateTime>("SELECT SYSUTCDATETIME() AS [Value]").SingleAsync(ct);
        var cutover = await context.Set<AttendanceRosterCutover>().Where(row => row.Id == 1)
            .Select(row => row.EffectiveFromUtc).SingleAsync(ct);

        var sessions = context.ClassSessions.AsNoTracking();
        if (scope.SemesterId is int semesterId)
            sessions = sessions.Where(session => session.CourseOffering.SemesterId == semesterId);
        if (scope.CourseOfferingId is int offeringId)
            sessions = sessions.Where(session => session.CourseOfferingId == offeringId);
        if (scope.From is DateTime from)
            sessions = sessions.Where(session => session.EndTime > from);
        if (scope.To is DateTime to)
            sessions = sessions.Where(session => session.StartTime < to);

        var frozen = context.Set<SessionAttendanceRoster>();
        var started = sessions.Where(session => session.StartTime <= now);
        var calculated = started.Where(session => session.StartTime >= cutover &&
            !frozen.Any(roster => roster.ClassSessionId == session.Id));
        var expected = AttendanceEligibilityQueries.AtScheduledStart(context, calculated)
            .Concat(from member in context.Set<SessionAttendanceMember>()
                    join session in started on member.ClassSessionId equals session.Id
                    select new AttendanceEligibilityQueries.Membership
                    { ClassSessionId = member.ClassSessionId, StudentId = member.StudentId });

        var membershipCounts = from member in expected
                               join mark in context.Attendances
                                   on new { member.ClassSessionId, member.StudentId }
                                   equals new { mark.ClassSessionId, mark.StudentId } into savedMarks
                               from saved in savedMarks.DefaultIfEmpty()
                               group saved by member.ClassSessionId into rows
                               select new
                               {
                                   SessionId = rows.Key,
                                   Expected = rows.Count(),
                                   Marked = rows.Count(mark => mark != null),
                                   Present = rows.Count(mark => mark != null && mark.Status == "Present"),
                                   PresentRateDenominator = rows.Count(mark => mark != null &&
                                       (mark.Status == "Present" || mark.Status == "Absent" || mark.Status == "Late"))
                               };

        var counts = from session in sessions
                     join entry in membershipCounts on session.Id equals entry.SessionId into summaries
                     from summary in summaries.DefaultIfEmpty()
                     let upcoming = session.StartTime > now
                     let known = !upcoming && (session.StartTime >= cutover ||
                         frozen.Any(roster => roster.ClassSessionId == session.Id))
                     select new SessionCounts
                     {
                         Id = session.Id,
                         Topic = session.Topic,
                         CourseOfferingId = session.CourseOfferingId,
                         CourseCode = session.CourseOffering.Course.Code,
                         CourseName = session.CourseOffering.Course.Name,
                         SemesterId = session.CourseOffering.SemesterId,
                         SemesterName = session.CourseOffering.Semester.Name,
                         StartTime = session.StartTime,
                         EndTime = session.EndTime,
                         Upcoming = upcoming,
                         RecordedCount = session.Attendances.Count,
                         ExpectedCount = known ? (int?)summary.Expected ?? 0 : null,
                         MarkedCount = known ? (int?)summary.Marked ?? 0 : null,
                         Present = (int?)summary.Present ?? 0,
                         PresentRateDenominator = (int?)summary.PresentRateDenominator ?? 0
                     };

        return counts.Select(row => new CoverageRow
        {
            Counts = row,
            Coverage = row.Upcoming ? AttendanceCoverage.Upcoming
                : row.ExpectedCount == null ? AttendanceCoverage.UnknownRoster
                : row.ExpectedCount == 0 ? AttendanceCoverage.NoStudentsExpected
                : row.MarkedCount == 0 ? AttendanceCoverage.Unmarked
                : row.MarkedCount < row.ExpectedCount ? AttendanceCoverage.PartiallyMarked
                : AttendanceCoverage.FullyMarked
        });
    }

    private static AttendanceSessionSummary Map(CoverageRow row)
    {
        var counts = row.Counts;
        return new(counts.Id, counts.Topic, counts.CourseOfferingId, counts.CourseCode, counts.CourseName,
            counts.SemesterId, counts.SemesterName,
            DateTime.SpecifyKind(counts.StartTime, DateTimeKind.Utc), DateTime.SpecifyKind(counts.EndTime, DateTimeKind.Utc),
            counts.RecordedCount, counts.MarkedCount, counts.ExpectedCount,
            counts.ExpectedCount - counts.MarkedCount, row.Coverage.ToString());
    }

    private static decimal? Ratio(long numerator, long denominator) =>
        denominator == 0 ? null : (decimal)numerator / denominator;
}
