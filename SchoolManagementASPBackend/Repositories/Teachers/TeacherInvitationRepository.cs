using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Teachers;

public sealed class TeacherInvitationRepository(SchoolDbContext context) : ITeacherInvitationRepository
{
    private static readonly PageSorting<TeacherInvitationListItemResponse> InvitationSorting = new(
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = x => x.Id,
            ["email"] = x => x.Email,
            ["departmentId"] = x => x.DepartmentId,
            ["departmentName"] = x => x.DepartmentName,
            ["createdAtUtc"] = x => x.CreatedAtUtc,
            ["expiresAtUtc"] = x => x.ExpiresAtUtc,
            ["acceptedAtUtc"] = x => x.AcceptedAtUtc,
            ["status"] = x => x.Status,
        },
        x => x.Id);

    public Task<(List<TeacherInvitationListItemResponse> Items, int TotalCount)> GetPageAsync(
        PageQuery pageQuery,
        TeacherInvitationStatus? requestedStatus,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var query = context.TeacherInvitations.AsNoTracking();

        if (requestedStatus.HasValue)
        {
            query = requestedStatus.Value switch
            {
                TeacherInvitationStatus.Pending =>
                    query.Where(i =>
                        i.Status == TeacherInvitationStatus.Pending &&
                        i.ExpiresAtUtc > now),

                TeacherInvitationStatus.Accepted =>
                    query.Where(i =>
                        i.Status == TeacherInvitationStatus.Accepted),

                TeacherInvitationStatus.Expired =>
                    query.Where(i =>
                        i.Status == TeacherInvitationStatus.Expired ||
                        (i.Status == TeacherInvitationStatus.Pending &&
                         i.ExpiresAtUtc <= now)),

                TeacherInvitationStatus.Revoked =>
                    query.Where(i =>
                        i.Status == TeacherInvitationStatus.Revoked),

                _ => query
            };
        }

        var items = query.Select(i => new TeacherInvitationListItemResponse
        {
            Id = i.Id,
            Email = i.Email,
            DepartmentId = i.DepartmentId,
            DepartmentName = i.Department.Name,
            CreatedAtUtc = i.CreatedAtUtc,
            ExpiresAtUtc = i.ExpiresAtUtc,
            AcceptedAtUtc = i.UsedAtUtc,
            Status = i.Status == TeacherInvitationStatus.Accepted ? nameof(TeacherInvitationStatus.Accepted)
                : i.Status == TeacherInvitationStatus.Revoked ? nameof(TeacherInvitationStatus.Revoked)
                : i.Status == TeacherInvitationStatus.Expired ||
                  (i.Status == TeacherInvitationStatus.Pending && i.ExpiresAtUtc <= now)
                    ? nameof(TeacherInvitationStatus.Expired)
                    : i.Status == TeacherInvitationStatus.Pending ? nameof(TeacherInvitationStatus.Pending)
                    : ((int)i.Status).ToString()
        });

        return InvitationSorting.ReadAsync(
            items, pageQuery, "createdAtUtc", cancellationToken, defaultDescending: true);
    }
}
