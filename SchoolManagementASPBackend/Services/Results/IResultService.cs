
using SchoolManagementASPBackend.DTOs.Results;

namespace SchoolManagementASPBackend.Services.Results
{
    public interface IResultService
    {
        Task<ResultResponse> RecordAsync(
            RecordResultRequest request, int userId,
            CancellationToken ct);

        Task<ResultResponse> UpdateAsync(
            int id, UpdateResultRequest request,
            int userId, CancellationToken ct);

        Task<ResultResponse> SubmitAsync(
            int id, int userId, CancellationToken ct);

        Task<ResultResponse> PublishAsync(
            int id, int adminUserId, CancellationToken ct);

        Task<ResultResponse> RejectAsync(
            int id, RejectResultRequest request,
            int adminUserId, CancellationToken ct);

        Task<IReadOnlyList<ResultResponse>> GetTeacherResultsAsync(
            int userId, CancellationToken ct);

        Task<IReadOnlyList<ResultResponse>> GetSubmittedResultsAsync(
            CancellationToken ct);

        Task<IReadOnlyList<ResultResponse>> GetMyResultsAsync(
            int userId, CancellationToken ct);

        Task<SemesterGpaResponse> GetSemesterGpaAsync(
            int userId, int semesterId, CancellationToken ct);

        Task<CgpaResponse> GetCgpaAsync(
            int userId, CancellationToken ct);
    }
}
