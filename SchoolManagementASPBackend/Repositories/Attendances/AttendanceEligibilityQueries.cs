using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Attendances;

internal static class AttendanceEligibilityQueries
{
    internal sealed class Membership
    {
        public int ClassSessionId { get; init; }
        public int StudentId { get; init; }
    }

    public static IQueryable<Membership> AtScheduledStart(SchoolDbContext context, IQueryable<ClassSession> sessions) =>
        from session in sessions
        join period in context.Set<EnrollmentEligibilityPeriod>()
            on session.CourseOfferingId equals period.CourseOfferingId
        where period.EffectiveFromUtc <= session.StartTime &&
            (period.EffectiveToUtc == null || session.StartTime < period.EffectiveToUtc)
        select new Membership { ClassSessionId = session.Id, StudentId = period.StudentId };
}
