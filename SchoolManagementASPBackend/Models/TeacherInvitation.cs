
namespace SchoolManagementASPBackend.Models
{
    public class TeacherInvitation
    {
        public int Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public int DepartmentId { get; set; }

        public string TokenHash { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }

        public DateTime? UsedAtUtc { get; set; }

        public int CreatedByUserId { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public Department Department { get; set; } = null!;

        public User CreatedBy { get; set; } = null!;

        public TeacherInvitationStatus Status { get; set; }
    = TeacherInvitationStatus.Pending;
    }
}
