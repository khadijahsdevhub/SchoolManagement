using System.ComponentModel.DataAnnotations;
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

        private readonly AttendanceRegisterService _registerService;

        private readonly AttendanceSessionSummaryService _summaryService;

        public AttendancesController(IAttendanceService service, AttendanceRegisterService registerService,
            AttendanceSessionSummaryService summaryService)
        {
            _service = service;
            _registerService = registerService;
            _summaryService = summaryService;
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

        [Authorize(Roles = "Teacher,SchoolAdmin")]
        [HttpGet("class-session/{classSessionId}/register")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<ActionResult<AttendanceRegisterResponse>> GetRegister(
            int classSessionId, [FromQuery] PageQuery pageQuery, [FromQuery] string? searchTerm,
            [FromQuery] string? markStatus, CancellationToken ct)
        {
            if (markStatus is null && Request.Query.ContainsKey(nameof(markStatus)))
                markStatus = string.Empty;

            return Ok(await _registerService.GetRegisterAsync(
                classSessionId, CurrentUserId, IsAdmin, pageQuery, searchTerm, markStatus, ct));
        }

        [Authorize(Roles = "Teacher,SchoolAdmin")]
        [HttpPut("class-session/{classSessionId}/marks")]
        public async Task<ActionResult<SaveAttendanceMarksResponse>> SaveMarks(
            int classSessionId, [FromBody] SaveAttendanceMarksRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken ct)
        {
            return Ok(await _registerService.SaveAsync(classSessionId, CurrentUserId, IsAdmin, key, request, ct));
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("sessions")]
        public async Task<ActionResult<AttendanceSessionPage>> GetSessions(
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromQuery, Range(1, int.MaxValue)] int? courseOfferingId,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? coverage,
            [FromQuery] PageQuery pageQuery, CancellationToken ct)
        {
            if (coverage is null && Request.Query.ContainsKey(nameof(coverage)))
                coverage = string.Empty;

            var scope = new AttendanceSessionScope(semesterId, courseOfferingId, from, to);
            return Ok(await _summaryService.GetDirectoryAsync(scope, coverage, pageQuery, ct));
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("overview")]
        public async Task<ActionResult<AttendanceOverviewResponse>> GetOverview(
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromQuery, Range(1, int.MaxValue)] int? courseOfferingId,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
        {
            var scope = new AttendanceSessionScope(semesterId, courseOfferingId, from, to);
            return Ok(await _summaryService.GetOverviewAsync(scope, ct));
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
