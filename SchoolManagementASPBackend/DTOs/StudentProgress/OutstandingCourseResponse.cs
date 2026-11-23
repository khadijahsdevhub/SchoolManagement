namespace SchoolManagementASPBackend.DTOs.StudentProgress
{
    public class OutstandingCourseResponse
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = "";
        public string CourseName { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
