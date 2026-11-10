using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.CourseOfferings
{
    public class CourseOfferingRequest
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int CourseId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int TeacherId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int SemesterId { get; set; }


    }
}
