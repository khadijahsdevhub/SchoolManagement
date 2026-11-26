using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.Programmes;

public sealed class ProgrammeStudentResponse
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string MatricNumber { get; init; } = string.Empty;
    public int Level { get; init; }
    public int AdmissionYear { get; init; }
}

public sealed class ProgrammeRosterResponse : PageMetadata
{
    public IReadOnlyList<ProgrammeStudentResponse> Students { get; init; } = [];
}
