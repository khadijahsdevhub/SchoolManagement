using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.AcademicSessions
{
    public class CreateAcademicSessionRequest
    {
        [Required]
        [StringLength(9, MinimumLength = 9)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }
    }
}