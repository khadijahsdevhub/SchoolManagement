
namespace SchoolManagementASPBackend.DTOs.Results
{
    public class ResultResponse
    {
        public int Id { get; set; }
        public int EnrollmentId { get; set; }

        public int StudentId { get; set; }
        public string MatricNumber { get; set; } = null!;

        public int CourseOfferingId { get; set; }
        public string CourseCode { get; set; } = null!;
        public string CourseName { get; set; } = null!;
        public int CreditUnits { get; set; }

        public int SemesterId { get; set; }
        public string SemesterName { get; set; } = null!;

        public decimal Score { get; set; }
        public string Grade { get; set; } = null!;
        public int GradePoint { get; set; }

        public string Status { get; set; } = null!;

        public DateTime? SubmittedAtUtc { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public DateTime? PublishedAtUtc { get; set; }

        public string? RejectionReason { get; set; }
    }
}
