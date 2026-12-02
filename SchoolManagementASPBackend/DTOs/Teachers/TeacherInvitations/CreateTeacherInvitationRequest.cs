using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations
{
    public class CreateTeacherInvitationRequest
    {
        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; }

        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }

        [Range(1, 168)]
        public int ValidityHours { get; set; }

    }
}
