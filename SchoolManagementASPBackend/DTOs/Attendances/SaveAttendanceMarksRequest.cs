namespace SchoolManagementASPBackend.DTOs.Attendances;

public sealed class SaveAttendanceMarksRequest
{
    public List<SaveAttendanceMarkItem?>? Marks { get; init; }
}

public sealed class SaveAttendanceMarkItem
{
    private string? expectedVersion;

    public int StudentId { get; init; }
    public string? Status { get; init; }
    public string? ExpectedVersion
    {
        get => expectedVersion;
        init
        {
            expectedVersion = value;
            HasExpectedVersion = true;
        }
    }

    internal bool HasExpectedVersion { get; private set; }
}

public sealed record SavedAttendanceMark(int StudentId, int Id, string Status, byte[] Version);
public sealed record SaveAttendanceMarksResponse(int ClassSessionId, IReadOnlyList<SavedAttendanceMark> Marks);
