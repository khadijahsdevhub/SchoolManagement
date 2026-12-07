namespace SchoolManagementASPBackend.DTOs.ClassSessions
{
    public class ClassSessionResponse
    {
        public int Id { get; set; }
        public string Topic { get; set; } = null!;
        public string Description { get; set; } = null!;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public int CourseOfferingId { get; set; }
        public string CourseCode { get; set; } = null!;
        public string CourseName { get; set; } = null!;
        public string TeacherName { get; set; } = null!;
        public string SemesterName { get; set; } = null!;
    }
}