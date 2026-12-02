namespace SchoolManagementASPBackend.DTOs.Teachers
{
    public class RegisterTeacherResponse
    {
        public int UserId { get; set; }

        public int TeacherId { get; set; }

        public string Email { get; set; } = string.Empty;

        public int DepartmentId { get; set; }
    }
}
