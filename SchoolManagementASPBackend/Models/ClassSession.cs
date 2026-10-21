namespace SchoolManagementASPBackend.Models
{
    public class ClassSession
    {
        public int Id { get; set; }
        public string Topic { get; set; }
        public string Description { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int CourseOfferingId { get; set; }
        public CourseOffering CourseOffering { get; set; }
        public ICollection<Attendance> Attendances { get; set; }
    }
}
