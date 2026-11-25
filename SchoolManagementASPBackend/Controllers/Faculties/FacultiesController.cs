
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Faculties;
using SchoolManagementASPBackend.DTOs.Overview;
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

        [Authorize(Roles = "SchoolAdmin")]
        [HttpGet("overview")]
        public async Task<ActionResult<FacultyOverviewResponse>> GetOverview([FromQuery] OverviewQuery query)
        {
            var facultyIds = query.GetFacultyIds(
                Request.Query["facultyId"].Count, Request.Query.ContainsKey("facultyIds"));
            return Ok(await _service.GetOverviewAsync(facultyIds, HttpContext.RequestAborted));
        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<FacultyResponse>> GetFacultyById(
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
