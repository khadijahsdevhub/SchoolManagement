using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Enrollments
{
    public class CreateEnrollmentRequest
    {
        [Range(1, int.MaxValue)]
        public int CourseOfferingId { get; set; }
    }
}
