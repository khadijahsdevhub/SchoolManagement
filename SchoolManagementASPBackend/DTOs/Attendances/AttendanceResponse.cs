namespace SchoolManagementASPBackend.DTOs.Attendances
{
    public class AttendanceResponse
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public int ClassSessionId { get; set; }
        public string ClassTopic { get; set; } = string.Empty;
        public DateTime ClassStartTime { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}