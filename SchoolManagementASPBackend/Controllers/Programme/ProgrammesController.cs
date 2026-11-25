using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Services.Programmes;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.Programmes
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class ProgrammesController : ControllerBase
    {
        private readonly IProgrammeService _programmeService;

        public ProgrammesController(IProgrammeService programmeService)
        {
            _programmeService = programmeService;
        }

        [HttpGet]
        public async Task<ActionResult<ProgrammePaginationResponse>> GetAll(
            [FromQuery] PageQuery pageQuery,
            [FromQuery, Range(1, int.MaxValue)] int? departmentId,
            CancellationToken cancellationToken)
        {
            var programmes = await _programmeService.GetAllAsync(
                pageQuery, departmentId, cancellationToken);

            return Ok(programmes);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProgrammeReadResponse>> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var programme = await _programmeService.GetByIdAsync(
                id,
                cancellationToken);

            return Ok(programme);
        }

        [HttpPost]
        public async Task<ActionResult<ProgrammeResponse>> Create(
            [FromBody] CreateProgrammeRequest request,
            CancellationToken cancellationToken)
        {
            var programme = await _programmeService.CreateAsync(
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = programme.Id },
                programme);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ProgrammeResponse>> Update(
            int id,
            [FromBody] UpdateProgrammeRequest request,
            CancellationToken cancellationToken)
        {
            var programme = await _programmeService.UpdateAsync(
                id,
                request,
                cancellationToken);

            return Ok(programme);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(
            int id,
            CancellationToken cancellationToken)
        {
            await _programmeService.DeleteAsync(
                id,
                cancellationToken);

            return NoContent();
        }
    }
}
