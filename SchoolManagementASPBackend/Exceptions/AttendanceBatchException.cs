namespace SchoolManagementASPBackend.Exceptions;

public sealed record AttendanceRowError(int Index, int? StudentId, string Code);

public sealed class AttendanceBatchException(
    int statusCode, string message, IReadOnlyList<AttendanceRowError> errors) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public IReadOnlyList<AttendanceRowError> Errors { get; } = errors;
}
