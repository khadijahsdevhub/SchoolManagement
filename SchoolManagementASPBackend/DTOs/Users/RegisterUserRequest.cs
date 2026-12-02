using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Users
{
    public class RegisterUserRequest
    {
        [EmailAddress]
        [Required]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;
        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;
        [Required]
        public string FirstName { get; set; } = string.Empty;
        [Required]
        public string LastName { get; set; } = string.Empty;

        public string PhoneNumber { get; set; }

    }
}
