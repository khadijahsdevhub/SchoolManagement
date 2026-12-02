namespace SchoolManagementASPBackend.DTOs.Users
{
    public class CurrentUserResponse
    {
        public string? Username { get; init; }
        public bool IsAuthenticated { get; init; }
        public string? Role { get; init; }
        public string? Permission { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
    }
}