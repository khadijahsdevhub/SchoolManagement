namespace SchoolManagementASPBackend.Models
{
    public class CourseOffering
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public int TeacherId { get; set; }
        public int SemesterId { get; set; }
        public Course Course { get; set; }
        public Teacher Teacher { get; set; }
        public Semester Semester { get; set; }
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<ClassSession> ClassSessions { get; set; } = new List<ClassSession>();


    }
}
