using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Faculties
{
    public class FacultyResponse
    {
        [Required]
        public int Id { get; set; }
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(10, MinimumLength = 1)]
        public string Code { get; set; } = string.Empty;
    }
}
