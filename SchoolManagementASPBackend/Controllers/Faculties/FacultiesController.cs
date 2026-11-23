
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Faculties;
using SchoolManagementASPBackend.Services.Faculties;

namespace SchoolManagementASPBackend.Controllers.Faculties
{
    [ApiController]
    [Route("api/[controller]")]
    public class FacultiesController : ControllerBase
    {
        private readonly IFacultyService _service;

        public FacultiesController(IFacultyService service)
        {
            _service = service;
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpPost]
        public async Task<ActionResult<FacultyResponse>> CreateFaculty(
            [FromBody] CreateFacultyRequest request)
        {
            var response = await _service.CreateAsync(
                request,
                HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetFacultyById),
                new { id = response.Id },
                response);
        }

        [Authorize]
        [HttpGet]
        public async Task<ActionResult<FacultyPaginationResponse>> GetFaculties(
            [FromQuery] FacultyQueryParameters query)
        {
            var response = await _service.GetAllAsync(
                query,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<FacultyResponse>> GetFacultyById(
            int id)
        {
            var response = await _service.GetByIdAsync(
                id,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<FacultyResponse>> UpdateFaculty(
            int id,
            [FromBody] UpdateFacultyRequest request)
        {
            var response = await _service.UpdateAsync(
                id,
                request,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteFaculty(int id)
        {
            await _service.DeleteAsync(
                id,
                HttpContext.RequestAborted);

            return NoContent();
        }
    }
}
