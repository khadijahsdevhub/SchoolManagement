
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Semesters;
using SchoolManagementASPBackend.Services.Semesters;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Semesters
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class SemestersController : ControllerBase
    {
        private readonly ISemesterService _service;

        public SemestersController(ISemesterService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<ActionResult<SemesterResponse>> Create(
            [FromBody] CreateSemesterRequest request)
        {
            var semester = await _service.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = semester.Id },
                semester);
        }

        [HttpGet]
        public async Task<ActionResult<SemesterPaginationResponse>> GetAll(
            [FromQuery] PageQuery pageQuery,
            [FromQuery, Range(1, int.MaxValue)] int? academicSessionId)
        {
            var semesters = await _service.GetAllAsync(pageQuery, HttpContext.RequestAborted, academicSessionId);
            return Ok(semesters);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<SemesterResponse>> GetById(int id)
        {
            var semester = await _service.GetByIdAsync(id);
            return Ok(semester);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<SemesterResponse>> Update(
            int id,
            [FromBody] UpdateSemesterRequest request)
        {
            var semester = await _service.UpdateAsync(id, request);
            return Ok(semester);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
