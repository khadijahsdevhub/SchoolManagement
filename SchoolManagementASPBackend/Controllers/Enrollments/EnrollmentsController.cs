
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Services.Enrollments;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Enrollments
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EnrollmentsController : ControllerBase
    {
        private readonly IEnrollmentService _service;

        public EnrollmentsController(IEnrollmentService service)
        {
            _service = service;
        }

        [Authorize(Roles = "Student")]
        [HttpPost]
        public async Task<ActionResult<EnrollmentResponse>> Enroll(
            [FromBody] CreateEnrollmentRequest request)
        {
            var response = await _service.EnrollAsync(
                GetAuthenticatedUserId(),
                request,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "Student")]
        [HttpGet("mine")]
        public async Task<ActionResult<EnrollmentPaginationResponse>> GetMine([FromQuery] PageQuery pageQuery)
        {
            var response = await _service.GetMineAsync(
                pageQuery, GetAuthenticatedUserId(),
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "Student")]
        [HttpGet("mine/{id:int}")]
        public async Task<ActionResult<EnrollmentResponse>> GetMineById(
            int id)
        {
            var response = await _service.GetMineByIdAsync(
                GetAuthenticatedUserId(),
                id,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "Student")]
        [HttpPatch("{id:int}/drop")]
        public async Task<ActionResult<EnrollmentResponse>> Drop(
            int id)
        {
            var response = await _service.DropAsync(
                GetAuthenticatedUserId(),
                id,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet]
        public async Task<ActionResult<EnrollmentPaginationResponse>> GetAll(
            [FromQuery] PageQuery pageQuery,
            [FromQuery, Range(1, int.MaxValue)] int? courseOfferingId,
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromQuery] string? status,
            [FromQuery] string? searchTerm)
        {
            // MVC binds blank strings as null. Only an omitted status means all statuses.
            if (status is null && Request.Query.ContainsKey(nameof(status)))
                status = string.Empty;

            var response = await _service.GetAllAsync(
                pageQuery, HttpContext.RequestAborted, courseOfferingId, semesterId, status, searchTerm);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("overview")]
        public async Task<ActionResult<EnrollmentOverviewResponse>> GetOverview(
            [FromQuery, Range(1, int.MaxValue)] int semesterId, CancellationToken cancellationToken)
        {
            return Ok(await _service.GetOverviewAsync(semesterId, cancellationToken));
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<EnrollmentResponse>> GetById(
            int id)
        {
            var response = await _service.GetByIdAsync(
                id,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        private int GetAuthenticatedUserId()
        {
            var userIdValue = 
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId) ||
                userId <= 0)
            {
                throw new UnauthorizedAccessException(
                    "Invalid authenticated user.");
            }

            return userId;
        }
    }
}
