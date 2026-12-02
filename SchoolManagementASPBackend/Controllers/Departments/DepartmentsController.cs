using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using SchoolManagementASPBackend.DTOs.Departments;
using SchoolManagementASPBackend.DTOs.Overview;
using SchoolManagementASPBackend.Services.Departments;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Departments
{

    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentsController :ControllerBase
    {
        private readonly IDepartmentService _service;

        public DepartmentsController (IDepartmentService service)
        {
            _service = service;
        }


        [Authorize(Roles = "SchoolAdmin")]
        [HttpPost]
        public async Task<ActionResult<DepartmentResponse>> CreateDepartment([FromBody] CreateDepartmentRequest request)
        {
            var response = await _service.CreateAsync(request, HttpContext.RequestAborted);

            return CreatedAtAction(nameof(GetDepartmentById), new { id = response.Id }, response);
        }

        [Authorize]
        [HttpGet]
        public async Task<ActionResult<DepartmentPaginationResponse>>
            GetDepartments(
                [FromQuery] PageQuery pageQuery,
                [FromQuery, Range(1, int.MaxValue)] int? facultyId,
                [FromQuery, Range(1, int.MaxValue)] int? courseId)
        {
            var isAdmin = User.IsInRole("SchoolAdmin");
            if (courseId.HasValue && !isAdmin)
                return Forbid();

            var response = await _service.GetAllAsync(
                pageQuery, facultyId, courseId, isAdmin, HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("overview")]
        public async Task<ActionResult<DepartmentOverviewResponse>> GetOverview([FromQuery] OverviewQuery query)
        {
            var facultyIds = query.GetFacultyIds(
                Request.Query["facultyId"].Count, Request.Query.ContainsKey("facultyIds"));
            return Ok(await _service.GetOverviewAsync(facultyIds, HttpContext.RequestAborted));
        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<DepartmentResponse>> GetDepartmentById(
            int id)
        {
            if (User.IsInRole("SchoolAdmin"))
            {
                var details = await _service.GetDetailsByIdAsync(id, HttpContext.RequestAborted);
                return Ok(details);
            }

            var response = await _service.GetByIdAsync(
                id,
                HttpContext.RequestAborted);

            return Ok(response);
        }


        [Authorize(Roles = "SchoolAdmin")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<DepartmentResponse>> UpdateDepartment(
            int id,
            [FromBody] UpdateDepartmentRequest request)
        {
            var response = await _service.UpdateAsync(
                id,
                request,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            await _service.DeleteAsync(
                id,
                HttpContext.RequestAborted);

            return NoContent();
        }

    }
}
