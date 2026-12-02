namespace SchoolManagementASPBackend.DTOs.Semesters
{
    public class SemesterResponse
    {
        public int Id { get; set; }
        public int? SemesterPosition { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public DateTime EnrollmentStartDate { get; set; }
        public DateTime EnrollmentEndDate { get; set; }
        public int AcademicSessionId { get; set; }
        public string AcademicSessionName { get; set; } = string.Empty;
    }
}
