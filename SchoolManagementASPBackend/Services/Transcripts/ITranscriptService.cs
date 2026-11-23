using SchoolManagementASPBackend.DTOs.Transcripts;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Transcripts
{
    public interface ITranscriptService
    {
        Task<TranscriptResponse> GetTranscriptAsync(
       PageQuery pageQuery,
       int studentId,
       CancellationToken cancellationToken);

        Task<TranscriptSemesterPageResponse> GetSemesterTranscriptAsync(
            PageQuery pageQuery,
            int studentId,
            int semesterId,
            CancellationToken cancellationToken);
    }
}
