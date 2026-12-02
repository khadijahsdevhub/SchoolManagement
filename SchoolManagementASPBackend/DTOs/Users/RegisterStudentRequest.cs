using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Users
{
    public class RegisterStudentRequest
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

        [Range(1, int.MaxValue)]
        [Required]
        public int ProgrammeId { get; set; }
        [Range(2000, 9999)]
        [Required]
        public int AdmissionYear { get; set; }

        [Range(100, 900)]
        [Required]
        public int Level { get; set; } 
    }
}

