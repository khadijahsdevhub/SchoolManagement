namespace SchoolManagementASPBackend.DTOs.ClassSessions;

public sealed record ClassSessionOverviewScope(int? SemesterId, int? CourseOfferingId);

public sealed record ClassSessionOverviewTotals(int UpcomingCount, int InProgressCount, int EndedCount);

public sealed record ClassSessionAgendaItem(
    int Id, string Topic, int CourseOfferingId, string CourseCode, string CourseName,
    string TeacherName, int SemesterId, string SemesterName, DateTime StartTime, DateTime EndTime);

public sealed record ClassSessionOverviewResponse(
    ClassSessionOverviewScope Scope, DateTime AsOfUtc, ClassSessionOverviewTotals Totals,
    IReadOnlyList<ClassSessionAgendaItem> Agenda);
