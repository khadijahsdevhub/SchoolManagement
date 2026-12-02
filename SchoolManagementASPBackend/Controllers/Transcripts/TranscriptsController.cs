
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Transcripts;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.AcademicRecords;
using SchoolManagementASPBackend.Services.Transcripts;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Transcripts;

[ApiController]
[Authorize]
[Route("api/transcripts")]
public class TranscriptsController : ControllerBase
{
    private readonly ITranscriptService _service;
    private readonly IAcademicRecordRepository _repository;

    public TranscriptsController(
        ITranscriptService service,
        IAcademicRecordRepository repository)
    {
        _service = service;
        _repository = repository;
    }

    [HttpGet("me")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<TranscriptResponse>> GetMine(
        [FromQuery] PageQuery pageQuery,
        CancellationToken cancellationToken)
    {
        var studentId = await GetCurrentStudentIdAsync(
            cancellationToken);

        var response = await _service.GetTranscriptAsync(
            pageQuery, studentId, cancellationToken);

        return Ok(response);
    }

    [HttpGet("students/{studentId:int}")]
    [Authorize(Roles = "SchoolAdmin")]
    public async Task<ActionResult<TranscriptResponse>> GetByStudent(
        [FromQuery] PageQuery pageQuery,
        int studentId,
        CancellationToken cancellationToken)
    {
        var response = await _service.GetTranscriptAsync(
            pageQuery, studentId, cancellationToken);

        return Ok(response);
    }

    [HttpGet("students/{studentId:int}/semesters/{semesterId:int}")]
    [Authorize(Roles = "SchoolAdmin")]
    public async Task<ActionResult<TranscriptSemesterPageResponse>>
        GetSemester(
            [FromQuery] PageQuery pageQuery,
            int studentId,
            int semesterId,
            CancellationToken cancellationToken)
    {
        var response = await _service.GetSemesterTranscriptAsync(
            pageQuery, studentId, semesterId, cancellationToken);

        return Ok(response);
    }

    private async Task<int> GetCurrentStudentIdAsync(
        CancellationToken cancellationToken)
    {
        var userIdValue =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            throw new UnauthorizedAccessException(
                "Invalid authenticated user.");

        var studentId = await _repository
            .GetStudentIdByUserIdAsync(
                userId, cancellationToken);

        return studentId
            ?? throw new ResourceNotFoundException(
                "Student profile not found.");
    }
}
