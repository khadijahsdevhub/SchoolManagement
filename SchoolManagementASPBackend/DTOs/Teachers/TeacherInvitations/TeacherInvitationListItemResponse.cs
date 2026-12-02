namespace SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations
{
    public class TeacherInvitationListItemResponse
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? AcceptedAtUtc { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
