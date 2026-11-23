
using SchoolManagementASPBackend.DTOs.Results;
using SchoolManagementASPBackend.Paging;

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

        Task<ResultPaginationResponse> GetTeacherResultsAsync(
            PageQuery pageQuery,
            int userId, CancellationToken ct);

        Task<ResultPaginationResponse> GetSubmittedResultsAsync(
            PageQuery pageQuery,
            CancellationToken ct);

        Task<ResultPaginationResponse> GetMyResultsAsync(
            PageQuery pageQuery,
            int userId, CancellationToken ct);

        Task<SemesterGpaResponse> GetSemesterGpaAsync(
            PageQuery pageQuery,
            int userId, int semesterId, CancellationToken ct);

        Task<CgpaResponse> GetCgpaAsync(
            int userId, CancellationToken ct);
    }
}
