using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Courses;
using SchoolManagementASPBackend.Services.Courses;
using SchoolManagementASPBackend.Paging;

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
        public async Task<ActionResult<CoursePaginationResponse>> GetAll([FromQuery] PageQuery pageQuery)
        {
            var courses = await _service.GetAllAsync(pageQuery, HttpContext.RequestAborted);

            return Ok(courses);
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

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);

            return NoContent();
        }
    }
}