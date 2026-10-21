namespace SchoolManagementASPBackend.Models
{
    public class Faculty
    {
        public int Id { get; private set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public ICollection<Department> Departments { get; set; }

    }
}
