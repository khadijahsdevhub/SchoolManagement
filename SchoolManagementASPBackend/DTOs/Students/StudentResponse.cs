using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.DTOs.Students
{
    public class StudentResponse
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ProgrammeId { get; set; }
        public string MatricNumber { get; set; } = string.Empty;
        public int Level { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ProgrammeName { get; set; } = string.Empty;
    }
}
