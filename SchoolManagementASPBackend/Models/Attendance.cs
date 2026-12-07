namespace SchoolManagementASPBackend.Models
{
    public class Attendance
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int ClassSessionId { get; set; }
        public string Status { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public Student Student { get; set; }
        public ClassSession ClassSession { get; set; }
    }
}
