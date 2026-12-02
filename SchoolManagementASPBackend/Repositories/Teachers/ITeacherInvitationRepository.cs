using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Teachers;

public interface ITeacherInvitationRepository
{
    Task<(List<TeacherInvitationListItemResponse> Items, int TotalCount)> GetPageAsync(
        PageQuery pageQuery,
        TeacherInvitationStatus? requestedStatus,
        DateTime now,
        CancellationToken cancellationToken);
}
