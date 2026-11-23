using SchoolManagementASPBackend.DTOs.Transcripts;

namespace SchoolManagementASPBackend.Services.Transcripts
{
    public interface ITranscriptService
    {
        Task<TranscriptResponse> GetTranscriptAsync(
       int studentId,
       CancellationToken cancellationToken);

        Task<TranscriptSemesterResponse> GetSemesterTranscriptAsync(
            int studentId,
            int semesterId,
            CancellationToken cancellationToken);
    }
}
