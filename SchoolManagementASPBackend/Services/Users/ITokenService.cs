namespace SchoolManagementASPBackend.Services.Users
{
    public interface ITokenService
    {
        string GenerateToken(int userId, string email, IEnumerable<string> roles);
    }
}
