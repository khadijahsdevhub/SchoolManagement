using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.DTOs.Users;

namespace SchoolManagementASPBackend.Services.Users
{
    public interface IAuthService
    {
        Task<RegisterUserResponse> RegisterUserAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken);
        Task<StudentResponse> RegisterStudentAsync(
           RegisterStudentRequest request,
           CancellationToken cancellationToken);
        Task<LoginResponse> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken);

        Task<CurrentUserResponse?> GetCurrentUserAsync(int userId,
            CancellationToken cancellationToken);
    }
}
