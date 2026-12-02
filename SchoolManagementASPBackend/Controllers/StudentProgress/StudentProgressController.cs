
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.StudentProgress;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.AcademicRecords;
using SchoolManagementASPBackend.Services.StudentProgress;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.StudentProgress;

[ApiController]
[Authorize]
[Route("api/student-progress")]
public class StudentProgressController : ControllerBase
{
    private readonly IStudentProgressService _service;
    private readonly IAcademicRecordRepository _repository;

    public StudentProgressController(
        IStudentProgressService service,
        IAcademicRecordRepository repository)
    {
        _service = service;
        _repository = repository;
    }

    [HttpGet("me")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<StudentProgressResponse>> GetMine(
        [FromQuery] PageQuery pageQuery,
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

        if (studentId == null)
            throw new ResourceNotFoundException(
                "Student profile not found.");

        var response = await _service.GetProgressAsync(
            pageQuery, studentId.Value, cancellationToken);

        return Ok(response);
    }

    [HttpGet("students/{studentId:int}")]
    [Authorize(Roles = "SchoolAdmin")]
    public async Task<ActionResult<StudentProgressResponse>>
        GetByStudent(
            [FromQuery] PageQuery pageQuery,
            int studentId,
            CancellationToken cancellationToken)
    {
        var response = await _service.GetProgressAsync(
            pageQuery, studentId, cancellationToken);

        return Ok(response);
    }
}
