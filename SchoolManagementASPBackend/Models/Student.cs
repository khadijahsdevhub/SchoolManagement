namespace SchoolManagementASPBackend.Models
{
    public class Student
    {
        public int Id { get; set; }
        public string MatricNumber { get; set; }
        public int Level { get; set; }
        public int AdmissionYear { get; set; }
        public int UserId { get; set; }
        public int ProgrammeId { get; set; }
        public User User { get; set; }
        public Programme Programme { get; set; } = null!;
        public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        
    }
}
