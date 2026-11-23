namespace SchoolManagementASPBackend.DTOs.Transcripts
{
    public class TranscriptCourseResponse
    {
        internal int EnrollmentId { get; init; }
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = "";
        public string CourseName { get; set; } = "";
        public int CreditUnits { get; set; }
        public decimal Score { get; set; }
        public string Grade { get; set; } = "";
        public int GradePoint { get; set; }
        public int QualityPoints { get; set; }
        public bool CountsTowardCGPA { get; set; }
    }
}
