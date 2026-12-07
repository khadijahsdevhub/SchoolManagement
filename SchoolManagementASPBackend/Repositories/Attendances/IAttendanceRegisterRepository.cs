using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Attendances;

public enum AttendanceRosterState { Unknown, Provisional, Verified }

public sealed record AttendanceRegisterSession(AttendanceSessionHeader Header, int TeacherUserId);
public sealed record AttendanceRosterScope(AttendanceRosterState State, DateTime EligibilityInstantUtc);
public sealed record AttendanceRegisterPage(
    IReadOnlyList<AttendanceRegisterStudent> Students, int TotalCount, AttendanceRegisterTotals Totals);

public interface IAttendanceRegisterRepository
{
    Task<T> InSessionTransactionAsync<T>(int sessionId, Func<Task<T>> operation, CancellationToken ct);
    Task<AttendanceRegisterSession?> GetSessionAsync(int sessionId, CancellationToken ct);
    Task<AttendanceRosterScope> PrepareRosterAsync(AttendanceSessionHeader session, CancellationToken ct);
    Task<AttendanceRegisterPage> ReadRegisterAsync(
        AttendanceSessionHeader session, AttendanceRosterScope roster, PageQuery page, string? searchTerm,
        string? markStatus, CancellationToken ct);
    Task<AttendanceSaveReceipt?> GetReceiptAsync(int sessionId, int userId, string key, CancellationToken ct);
    Task<HashSet<int>> GetExpectedStudentIdsAsync(int sessionId, int[] studentIds, CancellationToken ct);
    Task<Dictionary<int, Attendance>> GetMarksAsync(int sessionId, int[] studentIds, CancellationToken ct);
    void AddMark(Attendance mark);
    void ChangeMark(Attendance mark, string status);
    void AddReceipt(AttendanceSaveReceipt receipt);
    Task SaveChangesAsync(CancellationToken ct);
}
