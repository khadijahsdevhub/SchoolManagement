using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Services.Attendances;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Attendances
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AttendancesController : ControllerBase
    {
        private readonly IAttendanceService _service;

        public AttendancesController(IAttendanceService service)
        {
            _service = service;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(
                ClaimTypes.NameIdentifier)!);

        private bool IsAdmin =>
            User.IsInRole("SchoolAdmin");

        [Authorize(Roles = "Teacher,SchoolAdmin")]
        [HttpPost]
        public async Task<ActionResult<AttendanceResponse>> Mark(
            [FromBody] AttendanceRequest request,
            CancellationToken ct)
        {
            var response = await _service.MarkAsync(
                request, CurrentUserId, IsAdmin, ct);

            return StatusCode(
                StatusCodes.Status201Created, response);
        }

        [Authorize(Roles = "Teacher,SchoolAdmin")]
        [HttpPost("bulk")]
        public async Task<ActionResult<
            IReadOnlyList<AttendanceResponse>>> MarkBulk(
            [FromBody] BulkAttendanceRequest request,
            CancellationToken ct)
        {
            var response = await _service.MarkBulkAsync(
                request, CurrentUserId, IsAdmin, ct);

            return StatusCode(
                StatusCodes.Status201Created, response);
        }

        [Authorize(Roles = "Teacher,SchoolAdmin")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<AttendanceResponse>> Update(
            int id,
            [FromBody] UpdateAttendanceRequest request,
            CancellationToken ct)
        {
            var response = await _service.UpdateAsync(
                id, request.Status, CurrentUserId, IsAdmin, ct);

            return Ok(response);
        }

        [Authorize(Roles = "Teacher,SchoolAdmin")]
        [HttpGet("class-session/{classSessionId:int}")]
        public async Task<ActionResult<AttendancePaginationResponse>> GetByClassSession(
            [FromQuery] PageQuery pageQuery,
            int classSessionId,
            CancellationToken ct)
        {
            var response =
                await _service.GetByClassSessionAsync(
                    pageQuery, classSessionId, CurrentUserId, IsAdmin, ct);

            return Ok(response);
        }

        [Authorize(Roles = "Student")]
        [HttpGet("me")]
        public async Task<ActionResult<AttendancePaginationResponse>> GetMyAttendance(
            [FromQuery] PageQuery pageQuery,
            CancellationToken ct)
        {
            var response = await _service.GetMyAttendanceAsync(
                pageQuery, CurrentUserId, ct);

            return Ok(response);
        }

        [Authorize(Roles = "Student,Teacher,SchoolAdmin")]
        [HttpGet("summary/{studentId:int}/{courseOfferingId:int}")]
        public async Task<ActionResult<AttendanceSummaryResponse>> GetSummary(
                int studentId,
                int courseOfferingId,
                CancellationToken ct)
        {
            var response = await _service.GetSummaryAsync(
                studentId,
                courseOfferingId,
                CurrentUserId,
                IsAdmin,
                ct);

            return Ok(response);
        }
    }
}