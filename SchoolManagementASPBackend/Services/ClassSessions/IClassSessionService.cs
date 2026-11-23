using SchoolManagementASPBackend.DTOs.ClassSessions;
using System.Security.Claims;

namespace SchoolManagementASPBackend.Services.ClassSessions
{
    public interface IClassSessionService
    {
        Task<ClassSessionResponse> CreateAsync(
            ClassSessionRequest request,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<ClassSessionResponse>> GetAllAsync(
            int? courseOfferingId,
            DateTime? from,
            DateTime? to,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);

        Task<ClassSessionResponse> GetByIdAsync(
            int id,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);

        Task<ClassSessionResponse> UpdateAsync(
            int id,
            ClassSessionRequest request,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);

        Task DeleteAsync(
            int id,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);
    }
}