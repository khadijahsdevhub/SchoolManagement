using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.CourseOfferings
{
    public class CourseOfferingResponse
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int Id { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int CourseId { get; set; }

        [Required]
        public string CourseName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int TeacherId { get; set; }

        [Required]
        public string TeacherName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int SemesterId { get; set; }

        [Required]
        public string SemesterName { get; set; } = string.Empty;

        public string CourseCode { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int ActiveEnrollmentCount { get; set; }

        public DateTime SemesterStartDate { get; set; }
        public int AcademicSessionId { get; set; }
        public string AcademicSessionName { get; set; } = string.Empty;

    }
}
