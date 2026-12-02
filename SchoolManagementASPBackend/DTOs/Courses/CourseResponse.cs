using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Courses
{
    public class CourseResponse
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(10, MinimumLength = 1)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int CreditUnits { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }

        [Required]
        public string DepartmentName { get; set; }

        public int FacultyId { get; set; }
        public string FacultyName { get; set; } = string.Empty;

    }
}
