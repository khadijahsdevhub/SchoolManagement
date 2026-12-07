using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Repositories.Attendances;

namespace SchoolManagementASPBackend.Services.Attendances;

public sealed class AttendanceSessionSummaryService(IAttendanceSessionSummaryRepository repository)
{
    public Task<AttendanceSessionPage> GetDirectoryAsync(
        AttendanceSessionScope scope, string? coverage, PageQuery pageQuery, CancellationToken ct)
    {
        ValidateScope(scope);
        AttendanceCoverage? state = null;
        if (coverage is not null)
        {
            var value = coverage.Trim();
            var allowed = Enum.GetNames<AttendanceCoverage>();
            if (!allowed.Contains(value, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"Coverage must be one of: {string.Join(", ", allowed)}.");
            state = Enum.Parse<AttendanceCoverage>(value, ignoreCase: true);
        }

        return repository.ReadDirectoryAsync(scope, state, pageQuery, ct);
    }

    public Task<AttendanceOverviewResponse> GetOverviewAsync(AttendanceSessionScope scope, CancellationToken ct)
    {
        ValidateScope(scope);
        return repository.ReadOverviewAsync(scope, ct);
    }

    private static void ValidateScope(AttendanceSessionScope scope)
    {
        if ((scope.From is { } from && from.Kind != DateTimeKind.Utc) ||
            (scope.To is { } to && to.Kind != DateTimeKind.Utc))
            throw new ArgumentException("Attendance date bounds must be supplied in UTC.");
        if (scope.To <= scope.From)
            throw new ArgumentException("The 'to' date must be later than 'from'.");
    }
}
