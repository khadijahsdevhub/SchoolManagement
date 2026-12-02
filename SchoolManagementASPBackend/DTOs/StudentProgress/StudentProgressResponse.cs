using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.StudentProgress
{

    public class StudentProgressResponse : PageMetadata
    {
        public int StudentId { get; set; }
        public string MatricNumber { get; set; } = "";
        public string StudentName { get; set; } = "";
        public string ProgrammeName { get; set; } = "";
        public int CurrentLevel { get; set; }

        public decimal CGPA { get; set; }
        public string AcademicStanding { get; set; } = "";

        public int AttemptedCredits { get; set; }
        public int EarnedCredits { get; set; }
        public int? RequiredCredits { get; set; }
        public int? RemainingCredits { get; set; }
        public decimal? CompletionPercentage { get; set; }

        public int CompletedCourses { get; set; }
        public int FailedCourses { get; set; }
        public int InProgressCourses { get; set; }

        public bool? EligibleForGraduation { get; set; }

        public List<OutstandingCourseResponse> OutstandingCourses
        { get; set; } = new();
    }

}
