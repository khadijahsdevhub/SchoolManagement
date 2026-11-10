using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.Models
{
    public class User
    {
        public int Id { get; set; }

        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime? DeactivatedAtUtc { get; set; }

        public int? DeactivatedByUserId { get; set; }

        public Teacher? Teacher { get; set; }

        public Student? Student { get; set; }

        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }

}
