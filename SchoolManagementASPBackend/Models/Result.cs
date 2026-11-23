namespace SchoolManagementASPBackend.Models
{
    public class Result
    {
        public int Id { get; set; }

        public int EnrollmentId { get; set; }

        public decimal Score { get; set; }

        public string Grade { get; set; } = null!;

        public int GradePoint { get; set; }

        public string Status { get; set; } = "Draft";

        public DateTime? SubmittedAtUtc { get; set; }

        public DateTime? PublishedAtUtc { get; set; }

        public int? ReviewedByUserId { get; set; }

        public DateTime? ReviewedAtUtc { get; set; }

        public string? RejectionReason { get; set; }

        public Enrollment Enrollment { get; set; } = null!;

        public User? ReviewedByUser { get; set; }

        public byte[] RowVersion { get; set; } = null!;

    }
}