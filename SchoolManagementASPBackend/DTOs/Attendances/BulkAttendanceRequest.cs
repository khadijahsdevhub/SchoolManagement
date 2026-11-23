using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Attendances
{
    public class BulkAttendanceRequest
    {
        [Range(1, int.MaxValue)]
        public int ClassSessionId { get; set; }

        [Required]
        [MinLength(1)]
        public List<BulkAttendanceItem> Attendances { get; set; } = new();
    }

    public class BulkAttendanceItem
    {
        [Range(1, int.MaxValue)]
        public int StudentId { get; set; }

        [Required]
        public string Status { get; set; } = string.Empty;
    }
}