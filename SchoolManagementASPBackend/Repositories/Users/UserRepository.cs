using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Users
{
    public class UserRepository : IUserRepository
    {
        private readonly SchoolDbContext _context;

        public UserRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByEmailAsync(
            string email,
            CancellationToken cancellationToken)
        {

            return await _context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .SingleOrDefaultAsync(
                    u => u.Email == email,
                    cancellationToken);

        }

        public async Task<bool> EmailExistsAsync(
            string email,
            CancellationToken cancellationToken)
        {
            return await _context.Users
                .AnyAsync(
                    u => u.Email == email,
                    cancellationToken);
        }

        public async Task<User> CreateUserAsync(
            User user,
            CancellationToken cancellationToken)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);

            return user;
        }
    }
}
