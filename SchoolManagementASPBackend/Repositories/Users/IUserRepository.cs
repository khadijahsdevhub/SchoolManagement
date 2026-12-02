using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Users
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);

        Task<bool> EmailExistsAsync(
            string email,
            CancellationToken cancellationToken);

        Task<User> CreateUserAsync(
            User user,
            CancellationToken cancellationToken);
    }
}
