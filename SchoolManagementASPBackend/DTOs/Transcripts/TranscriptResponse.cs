using SchoolManagementASPBackend.Paging;
namespace SchoolManagementASPBackend.DTOs.Transcripts
{
    public class TranscriptResponse : PageMetadata
    {
        public int StudentId { get; set; }
        public string MatricNumber { get; set; } = "";
        public string StudentName { get; set; } = "";
        public string ProgrammeName { get; set; } = "";
        public int CurrentLevel { get; set; }

        public int TotalAttemptedCredits { get; set; }
        public int TotalEarnedCredits { get; set; }
        public decimal CGPA { get; set; }

        public List<TranscriptSemesterResponse> Semesters { get; set; } = new();
    }
}
