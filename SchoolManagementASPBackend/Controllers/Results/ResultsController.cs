
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Results;
using SchoolManagementASPBackend.Services.Results;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Results
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ResultsController : ControllerBase
    {
        private readonly IResultService _service;

        public ResultsController(IResultService service)
        {
            _service = service;
        }

        private int CurrentUserId()
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(value, out var userId) ||
                userId <= 0)
            {
                throw new UnauthorizedAccessException(
                    "Invalid authenticated user.");
            }

            return userId;
        }

        // TEACHER: Record result
        [Authorize(Roles = "Teacher")]
        [HttpPost]
        public async Task<ActionResult<ResultResponse>> Record(
            [FromBody] RecordResultRequest request,
            CancellationToken ct)
        {
            var result = await _service.RecordAsync(
                request, CurrentUserId(), ct);

            return StatusCode(StatusCodes.Status201Created, result);
        }

        // TEACHER: Update draft/rejected result
        [Authorize(Roles = "Teacher")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ResultResponse>> Update(
            int id,
            [FromBody] UpdateResultRequest request,
            CancellationToken ct)
        {
            return Ok(await _service.UpdateAsync(
                id, request, CurrentUserId(), ct));
        }

        // TEACHER: Submit for approval
        [Authorize(Roles = "Teacher")]
        [HttpPost("{id:int}/submit")]
        public async Task<ActionResult<ResultResponse>> Submit(
            int id, CancellationToken ct)
        {
            return Ok(await _service.SubmitAsync(
                id, CurrentUserId(), ct));
        }

        // TEACHER: View assigned results
        [Authorize(Roles = "Teacher")]
        [HttpGet("teacher")]
        public async Task<ActionResult<ResultPaginationResponse>>
            GetTeacherResults([FromQuery] PageQuery pageQuery, CancellationToken ct)
        {
            return Ok(await _service.GetTeacherResultsAsync(
                pageQuery, CurrentUserId(), ct));
        }

        // SCHOOL ADMIN: View submitted results
        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("submitted")]
        public async Task<ActionResult<ResultPaginationResponse>>
            GetSubmitted([FromQuery] PageQuery pageQuery, CancellationToken ct)
        {
            return Ok(await _service.GetSubmittedResultsAsync(pageQuery, ct));
        }

        // SCHOOL ADMIN: Approve and publish
        [Authorize(Roles = "SchoolAdmin")]
        [HttpPost("{id:int}/publish")]
        public async Task<ActionResult<ResultResponse>> Publish(
            int id, CancellationToken ct)
        {
            return Ok(await _service.PublishAsync(
                id, CurrentUserId(), ct));
        }

        // SCHOOL ADMIN: Reject result
        [Authorize(Roles = "SchoolAdmin")]
        [HttpPost("{id:int}/reject")]
        public async Task<ActionResult<ResultResponse>> Reject(
            int id,
            [FromBody] RejectResultRequest request,
            CancellationToken ct)
        {
            return Ok(await _service.RejectAsync(
                id, request, CurrentUserId(), ct));
        }

        // STUDENT: View own published results
        [Authorize(Roles = "Student")]
        [HttpGet("my")]
        public async Task<ActionResult<ResultPaginationResponse>>
            GetMyResults([FromQuery] PageQuery pageQuery, CancellationToken ct)
        {
            return Ok(await _service.GetMyResultsAsync(
                pageQuery, CurrentUserId(), ct));
        }

        // STUDENT: Semester GPA
        [Authorize(Roles = "Student")]
        [HttpGet("my/semesters/{semesterId:int}/gpa")]
        public async Task<ActionResult<SemesterGpaResponse>>
            GetSemesterGpa([FromQuery] PageQuery pageQuery, int semesterId, CancellationToken ct)
        {
            return Ok(await _service.GetSemesterGpaAsync(
                pageQuery, CurrentUserId(), semesterId, ct));
        }

        // STUDENT: CGPA
        [Authorize(Roles = "Student")]
        [HttpGet("my/cgpa")]
        public async Task<ActionResult<CgpaResponse>>
            GetCgpa(CancellationToken ct)
        {
            return Ok(await _service.GetCgpaAsync(
                CurrentUserId(), ct));
        }
    }
}
