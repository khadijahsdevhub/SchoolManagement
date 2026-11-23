using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Attendances
{
    public class UpdateAttendanceRequest
    {
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = string.Empty;
    }
}