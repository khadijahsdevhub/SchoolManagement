namespace SchoolManagementASPBackend.Models
{
    public class Semester
    {
        public int Id { get; set; }
        public int? SemesterPosition { get; set; }
        public string Name { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }


        // Student enrollment window (UTC)
        public DateTime EnrollmentStartDate { get; set; }
        public DateTime EnrollmentEndDate { get; set; }

        public int AcademicSessionId { get; set; }
        public AcademicSession AcademicSession { get; set; } = null!;
        public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
    }
}
