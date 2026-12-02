namespace SchoolManagementASPBackend.Models
{
    public class Teacher
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int DepartmentId { get; set; }
        public Department Department { get; set; }
        public User User { get; set; }
        public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
    }
}
