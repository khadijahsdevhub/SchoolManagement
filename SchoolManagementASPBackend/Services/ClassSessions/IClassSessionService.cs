using SchoolManagementASPBackend.DTOs.ClassSessions;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.ClassSessions
{
    public interface IClassSessionService
    {
        Task<ClassSessionResponse> CreateAsync(
            ClassSessionRequest request,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);

        Task<ClassSessionPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            int? courseOfferingId,
            int? semesterId,
            DateTime? from,
            DateTime? to,
            ClaimsPrincipal user,
            CancellationToken cancellationToken);

        Task<ClassSessionOverviewResponse> GetOverviewAsync(
            ClassSessionOverviewScope scope, CancellationToken cancellationToken);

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