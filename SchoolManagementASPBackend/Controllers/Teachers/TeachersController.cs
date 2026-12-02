using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.Services.Teachers;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Teachers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class TeachersController : ControllerBase
    {
        private readonly ITeacherService _service;

        public TeachersController(ITeacherService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<TeacherPaginationResponse>>
            GetAll([FromQuery] PageQuery pageQuery)
        {
            var response = await _service.GetAllAsync(pageQuery, HttpContext.RequestAborted);

            return Ok(response);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TeacherResponse>> GetById(int id)
        {
            var response = await _service.GetByIdAsync(id);

            return Ok(response);
        }

        [HttpGet("department/{departmentId:int}")]
        public async Task<ActionResult<TeacherPaginationResponse>>
            GetByDepartment([FromQuery] PageQuery pageQuery, int departmentId, [FromQuery] bool? isActive)
        {
            var response = await _service
                .GetByDepartmentIdAsync(pageQuery, departmentId, HttpContext.RequestAborted, isActive);

            return Ok(response);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<TeacherResponse>> Update(
            int id,
            [FromBody] UpdateTeacherRequest request)
        {
            var response = await _service.UpdateAsync(id, request);

            return Ok(response);
        }

        [HttpPatch("{id:int}/deactivate")]
        public async Task<ActionResult<TeacherResponse>> Deactivate(
            int id,
            CancellationToken cancellationToken)
        {
            var adminUserId = GetCurrentUserId();

            var response = await _service.DeactivateAsync(
                id,
                adminUserId,
                cancellationToken);

            return Ok(response);
        }

        [HttpPatch("{id:int}/reactivate")]
        public async Task<ActionResult<TeacherResponse>> Reactivate(
            int id,
            CancellationToken cancellationToken)
        {
            var adminUserId = GetCurrentUserId();

            var response = await _service.ReactivateAsync(
                id,
                adminUserId,
                cancellationToken);

            return Ok(response);
        }

        private int GetCurrentUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out var id) || id <= 0)
            {
                throw new UnauthorizedAccessException(
                    "Invalid authenticated user.");
            }

            return id;
        }
    }
}