namespace SchoolManagementASPBackend.Models
{
    public class Enrollment
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int CourseOfferingId { get; set; }

        public DateTime EnrollmentDate { get; set; }
        public string Status { get; set; }
        public Student Student { get; set; }
        public CourseOffering CourseOffering { get; set; }
        public Result? Result { get; set; }
    }
}
