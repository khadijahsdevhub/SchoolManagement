using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.ClassSessions
{
    public class ClassSessionRequest
    {
        [Range(1, int.MaxValue)]
        public int CourseOfferingId { get; set; }

        [Required]
        [StringLength(200)]
        public string Topic { get; set; } = null!;

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = null!;

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }
    }
}