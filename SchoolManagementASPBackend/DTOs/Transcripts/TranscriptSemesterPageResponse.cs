using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.Transcripts;

public sealed class TranscriptSemesterPageResponse : PageMetadata
{
    public int SemesterId { get; init; }
    public string SemesterName { get; init; } = "";
    public string AcademicSessionName { get; init; } = "";
    public int AttemptedCredits { get; init; }
    public int EarnedCredits { get; init; }
    public decimal GPA { get; init; }
    public List<TranscriptCourseResponse> Courses { get; init; } = [];
}
