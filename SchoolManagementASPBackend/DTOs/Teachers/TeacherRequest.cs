using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Teachers
{
    public class TeacherRequest
    {

        [Required]
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string TeacherName { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string DepartmentName { get; set; } = string.Empty;

    }
}
