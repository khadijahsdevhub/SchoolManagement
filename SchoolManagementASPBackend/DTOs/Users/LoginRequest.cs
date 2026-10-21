using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Users
{
    public class LoginRequest
    {
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
