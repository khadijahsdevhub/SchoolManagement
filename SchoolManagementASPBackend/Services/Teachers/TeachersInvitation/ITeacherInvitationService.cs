using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Teachers.TeachersInvitation
{
    public interface ITeacherInvitationService
    {
        Task<TeacherInvitationResponse> CreateInvitationAsync(
        CreateTeacherInvitationRequest request,
        int createdByUserId,
        CancellationToken cancellationToken = default);

        Task<RegisterTeacherResponse> RegisterTeacherAsync(RegisterTeacherRequest request, CancellationToken cancellationToken = default);

        Task<TeacherInvitationPaginationResponse> GetInvitationsAsync(
          PageQuery pageQuery,
          string? status = null,
          CancellationToken cancellationToken = default);

        Task<TeacherInvitationListItemResponse> GetInvitationByIdAsync(
                int id,
                CancellationToken cancellationToken = default);

        Task<TeacherInvitationListItemResponse> RevokeInvitationAsync(
                int id,
                CancellationToken cancellationToken = default);

        Task<TeacherInvitationResponse> ResendInvitationAsync(
                int id,
                int createdByUserId,
                CancellationToken cancellationToken = default);

    }
}
