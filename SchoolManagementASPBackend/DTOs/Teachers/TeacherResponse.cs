using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Teachers
{
    public class TeacherResponse
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;

        public bool IsActive { get; set; }
        public DateTime? DeactivatedAtUtc { get; set; }
    }
}
