using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Semesters
{
    public class UpdateSemesterRequest
    {
        private int? _semesterPosition;

        internal bool HasSemesterPosition { get; private set; }

        [Range(1, 2)]
        public int? SemesterPosition
        {
            get => _semesterPosition;
            set
            {
                _semesterPosition = value;
                HasSemesterPosition = true;
            }
        }

        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        public DateTime EnrollmentStartDate { get; set; }
        public DateTime EnrollmentEndDate { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int AcademicSessionId { get; set; }
    }
}
