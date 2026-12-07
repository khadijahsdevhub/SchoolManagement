using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.DTOs.Overview;
using SchoolManagementASPBackend.DTOs.Users;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Services.Attendances;
using SchoolManagementASPBackend.Services.Enrollments;
using SchoolManagementASPBackend.Services.Overview;
using SchoolManagementASPBackend.Services.Students;
using SchoolManagementASPBackend.Services.Users;

namespace SchoolManagementASPBackend.Controllers.Students
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentsController : ControllerBase
    {
        private readonly IStudentService _service;

        public StudentsController(IStudentService service)
        {
            _service = service;
        }


        [Authorize(Policy = "CanManageStudents")]
        [HttpPost]
        public async Task<ActionResult<StudentResponse>> CreateStudent([FromBody]
       CreateStudentRequest request)
        {
            var response = await _service.CreateStudentAsync(
           request,
           HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetStudentById),
                new { id = response.Id },
                response);

        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<StudentResponse>> GetStudentById(int id)
        {
            var response = User.IsInRole("SchoolAdmin")
                ? await _service.GetAdminStudentByIdAsync(id, HttpContext.RequestAborted)
                : await _service.GetStudentByIdAsync(id, HttpContext.RequestAborted);

            if (response is null)
            {
                return NotFound();
            }

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("{id:int}/enrollments")]
        public async Task<ActionResult<StudentEnrollmentsPage>> GetEnrollments(
            int id, [FromQuery] PageQuery pageQuery,
            [FromQuery, Range(1, int.MaxValue)] int? academicSessionId,
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromServices] IEnrollmentService enrollmentService, CancellationToken cancellationToken)
        {
            return Ok(await enrollmentService.GetStudentEnrollmentsAsync(
                id, pageQuery, academicSessionId, semesterId, cancellationToken));
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("{id:int}/attendance")]
        public async Task<ActionResult<StudentAttendancePage>> GetAttendance(
            int id, [FromQuery] PageQuery pageQuery,
            [FromQuery, Range(1, int.MaxValue)] int? academicSessionId,
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromQuery, Range(1, int.MaxValue)] int? courseId,
            [FromServices] IAttendanceService attendanceService, CancellationToken cancellationToken)
        {
            return Ok(await attendanceService.GetStudentAttendanceAsync(
                id, pageQuery, academicSessionId, semesterId, courseId, cancellationToken));
        }

        [Authorize(Policy = "CanManageStudents")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<StudentResponse>> UpdateStudent(int id, [FromBody] CreateStudentRequest request)
        {
            var response = await _service.UpdateStudentAsync(
            id,
            request,
            HttpContext.RequestAborted);
            return Ok(response);
        }

        [Authorize]
        [HttpGet]
        public async Task<ActionResult<StudentPaginationResponse>> GetStudents(
        [FromQuery] StudentQueryParameters parameters)
        {
            var response = User.IsInRole("SchoolAdmin")
                ? await _service.GetAdminStudentsAsync(parameters, HttpContext.RequestAborted)
                : await _service.GetStudentsAsync(parameters, HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("overview")]
        public async Task<ActionResult<StudentOverviewResponse>> GetOverview(
            [FromQuery, Range(1, int.MaxValue)] int? facultyId,
            [FromQuery, Range(1, int.MaxValue)] int? departmentId,
            [FromQuery, Range(1, int.MaxValue)] int? programmeId,
            [FromServices] PeopleOverviewService overviewService, CancellationToken cancellationToken)
        {
            return Ok(await overviewService.GetStudentsAsync(facultyId, departmentId, programmeId, cancellationToken));
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpPost("register")]
        public async Task<ActionResult<StudentResponse>> RegisterStudent(
            RegisterStudentRequest request, [FromServices] IAuthService authService,
            CancellationToken cancellationToken)
        {
            var response = await authService.RegisterStudentAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetStudentById), new { id = response.Id }, response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpPut("{id:int}/profile")]
        public async Task<ActionResult<StudentResponse>> UpdateProfile(
            int id, UpdateStudentProfileRequest request, CancellationToken cancellationToken)
        {
            return Ok(await _service.UpdateProfileAsync(id, request, cancellationToken));
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpPatch("{id:int}/deactivate")]
        public Task<ActionResult<StudentResponse>> Deactivate(int id, CancellationToken cancellationToken) =>
            SetAccountStatus(id, false, cancellationToken);

        [Authorize(Roles = "SchoolAdmin")]
        [HttpPatch("{id:int}/reactivate")]
        public Task<ActionResult<StudentResponse>> Reactivate(int id, CancellationToken cancellationToken) =>
            SetAccountStatus(id, true, cancellationToken);

        private async Task<ActionResult<StudentResponse>> SetAccountStatus(
            int id, bool isActive, CancellationToken cancellationToken)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminUserId) || adminUserId <= 0)
                return Unauthorized();

            return Ok(await _service.SetAccountStatusAsync(id, isActive, adminUserId, cancellationToken));
        }
    }
}
