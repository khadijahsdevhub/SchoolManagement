namespace SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations
{
    public class TeacherInvitationResponse
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public int DepartmentId { get; set; } 
        public DateTime ExpiresAtUtc { get; set; }
        public string Token { get; set; } = string.Empty;
    }
}
