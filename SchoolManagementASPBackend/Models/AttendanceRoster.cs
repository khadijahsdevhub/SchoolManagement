namespace SchoolManagementASPBackend.Models;

public sealed class EnrollmentEligibilityPeriod
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseOfferingId { get; set; }
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
}

public sealed class AttendanceRosterCutover
{
    public int Id { get; set; }
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime CaptureFloorUtc { get; set; }
}

public sealed class SessionAttendanceRoster
{
    public int ClassSessionId { get; set; }
    public DateTime EligibilityInstantUtc { get; set; }
    public ICollection<SessionAttendanceMember> Members { get; set; } = [];
}

public sealed class SessionAttendanceMember
{
    public int ClassSessionId { get; set; }
    public int StudentId { get; set; }
}

public sealed class AttendanceSaveReceipt
{
    public int ClassSessionId { get; set; }
    public int UserId { get; set; }
    public string Key { get; set; } = null!;
    public string PayloadHash { get; set; } = null!;
    public string ResponseJson { get; set; } = null!;
}
