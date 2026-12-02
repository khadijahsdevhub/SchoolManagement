using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Attendances
{
    public class AttendanceRequest
    {
        [Range(1, int.MaxValue)]
        public int StudentId { get; set; }

        [Range(1, int.MaxValue)]
        public int ClassSessionId { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = string.Empty;
    }
}