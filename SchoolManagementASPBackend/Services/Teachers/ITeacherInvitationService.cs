using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;

namespace SchoolManagementASPBackend.Services.Teachers
{
    public interface ITeacherInvitationService
    {
        Task<TeacherInvitationResponse> CreateInvitationAsync(
        CreateTeacherInvitationRequest request,
        int createdByUserId,
        CancellationToken cancellationToken = default);

        Task<RegisterTeacherResponse> RegisterTeacherAsync(RegisterTeacherRequest request, CancellationToken cancellationToken = default);
    }
}
