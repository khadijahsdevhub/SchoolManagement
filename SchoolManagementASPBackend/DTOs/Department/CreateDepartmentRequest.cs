using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Departments
{
    public class CreateDepartmentRequest
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Code { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int FacultyId { get; set; }
    }
}