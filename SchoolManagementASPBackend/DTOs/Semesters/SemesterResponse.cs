namespace SchoolManagementASPBackend.DTOs.Semesters
{
    public class SemesterResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int AcademicSessionId { get; set; }
        public string AcademicSessionName { get; set; } = string.Empty;
    }
}