using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.Models
{
    public class Department
    {
        public int Id { get; set; }

        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int FacultyId { get; set; }
        public Faculty Faculty { get; set; }
        public ICollection<Programme> Programmes { get; set; } = new List<Programme>();
        public ICollection<Course> Courses { get; set; } = new List<Course>();
        public ICollection<Teacher> Teachers { get; set; } = new List<Teacher>();

    }
}
