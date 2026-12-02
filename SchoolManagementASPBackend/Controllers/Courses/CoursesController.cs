using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Courses;
using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Services.Courses;
using SchoolManagementASPBackend.Paging;
using System.ComponentModel.DataAnnotations;
using SchoolManagementASPBackend.DTOs.Curricula;
using SchoolManagementASPBackend.Services.Curricula;

namespace SchoolManagementASPBackend.Controllers.Courses
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _service;

        public CoursesController(ICourseService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<ActionResult<CourseResponse>> Create(
            [FromBody] CreateCourseRequest request)
        {
            var course = await _service.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = course.Id },
                course);
        }

        [HttpGet]
        public async Task<ActionResult<CoursePaginationResponse>> GetAll(
            [FromQuery] PageQuery pageQuery,
            [FromQuery] ProgrammeDepartmentQuery departments,
            [FromQuery, Range(1, int.MaxValue)] int? facultyId,
            [FromQuery] string? searchTerm)
        {
            var departmentIds = departments.GetDepartmentIds(Request.Query["departmentId"].Count,
                Request.Query.ContainsKey("departmentIds"));
            var courses = await _service.GetAllAsync(pageQuery, HttpContext.RequestAborted, departmentIds, facultyId, searchTerm);

            return Ok(courses);
        }

        [HttpGet("overview")]
        public async Task<ActionResult<CourseOverviewResponse>> GetOverview(
            [FromQuery, Range(1, int.MaxValue)] int? facultyId,
            [FromQuery, Range(1, int.MaxValue)] int? departmentId,
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            CancellationToken cancellationToken)
        {
            return Ok(await _service.GetOverviewAsync(new CourseOverviewScope(facultyId, departmentId, semesterId), cancellationToken));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CourseResponse>> GetById(int id)
        {
            var course = await _service.GetByIdAsync(id);

            return Ok(course);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<CourseResponse>> Update(
            int id,
            [FromBody] UpdateCourseRequest request)
        {
            var course = await _service.UpdateAsync(id, request);

            return Ok(course);
        }

        [HttpGet("{id:int}/curriculum-placements")]
        public async Task<ActionResult<CourseCurriculumPlacementsResponse>> GetCurriculumPlacements(
            int id, [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            return Ok(await curriculum.GetCoursePlacementsAsync(id, cancellationToken));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);

            return NoContent();
        }
    }
}
