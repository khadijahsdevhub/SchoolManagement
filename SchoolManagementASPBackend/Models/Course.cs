namespace SchoolManagementASPBackend.Models
{
    public class Course
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public int CreditUnits { get; set; }
        public int DepartmentId { get; set; }
        public Department Department { get; set; }
        public ICollection<CourseOffering> CourseOfferings { get; set; }
    }
}
