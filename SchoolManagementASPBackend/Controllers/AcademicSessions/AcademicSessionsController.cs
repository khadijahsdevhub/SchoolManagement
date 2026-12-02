using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.AcademicSessions;
using SchoolManagementASPBackend.Services.AcademicSessions;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.AcademicSessions
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class AcademicSessionsController : ControllerBase
    {
        private readonly IAcademicSessionService _service;

        public AcademicSessionsController(IAcademicSessionService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<ActionResult<AcademicSessionResponse>> CreateAsync([FromBody] CreateAcademicSessionRequest request )
        {
            var academicSession = await _service.CreateAsync(request);

            return CreatedAtAction(nameof(GetById), new { id = academicSession.Id }, academicSession);
        }

        [HttpGet]
        public async Task<ActionResult<AcademicSessionPaginationResponse>> GetAll([FromQuery] PageQuery pageQuery)
        {
            var courses = await _service.GetAllAsync(pageQuery, HttpContext.RequestAborted);

            return Ok(courses);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<AcademicSessionResponse>> GetById(int id)
        {
            var course = await _service.GetByIdAsync(id);

            return Ok(course);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<AcademicSessionResponse>> Update(
            int id,
            [FromBody] UpdateAcademicSessionRequest request)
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
