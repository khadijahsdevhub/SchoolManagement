namespace SchoolManagementASPBackend.DTOs.Transcripts
{
    public class TranscriptSemesterResponse
    {
        public int SemesterId { get; set; }
        public string SemesterName { get; set; } = "";
        public string AcademicSessionName { get; set; } = "";

        public int AttemptedCredits { get; set; }
        public int EarnedCredits { get; set; }
        public decimal GPA { get; set; }

        public List<TranscriptCourseResponse> Courses { get; set; } = new();
    }
}
