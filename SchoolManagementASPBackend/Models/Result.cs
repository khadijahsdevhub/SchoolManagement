namespace SchoolManagementASPBackend.Models
{
    public class Result
    {
        public int Id { get; set; }
        public int EnrollmentId { get; set; }
        public decimal Score { get; set; }
        public char Grade { get; set; }
        public int GradePoint { get; set; }

        public Enrollment Enrollment { get; set; }

    }
}
