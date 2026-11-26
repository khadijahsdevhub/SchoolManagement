using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Services.Programmes;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Services.Curricula;
using SchoolManagementASPBackend.DTOs.Curricula;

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
            [FromQuery] ProgrammeDepartmentQuery departments,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var programmes = await _programmeService.GetAllAsync(
                pageQuery, GetDepartmentIds(departments), searchTerm, cancellationToken);

            return Ok(programmes);
        }

        [HttpGet("overview")]
        public async Task<ActionResult<ProgrammeOverviewResponse>> GetOverview(
            [FromQuery] ProgrammeDepartmentQuery departments, CancellationToken cancellationToken)
        {
            return Ok(await _programmeService.GetOverviewAsync(GetDepartmentIds(departments), cancellationToken));
        }

        private int[] GetDepartmentIds(ProgrammeDepartmentQuery departments) =>
            departments.GetDepartmentIds(Request.Query["departmentId"].Count,
                Request.Query.ContainsKey("departmentIds"));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProgrammeDetailsResponse>> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var programme = await _programmeService.GetByIdAsync(
                id,
                cancellationToken);

            return Ok(programme);
        }

        [HttpGet("{id:int}/students")]
        public async Task<ActionResult<ProgrammeRosterResponse>> GetStudents(
            int id,
            [FromQuery] PageQuery pageQuery,
            [FromQuery, Range(1, int.MaxValue)] int? level,
            [FromQuery, Range(1, int.MaxValue)] int? admissionYear,
            CancellationToken cancellationToken)
        {
            return Ok(await _programmeService.GetStudentsAsync(id, pageQuery, level, admissionYear, cancellationToken));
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

        [HttpGet("{id:int}/curriculum")]
        public async Task<ActionResult<CurriculumResponse>> GetCurriculum(
            int id,
            [FromQuery, Range(1, int.MaxValue)] int? level,
            [FromQuery, Range(1, int.MaxValue)] int? studyYear,
            [FromQuery, Range(1, 2)] int? semesterPosition,
            [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            return Ok(await curriculum.GetProgrammeCurriculumAsync(id, level, studyYear, semesterPosition, cancellationToken));
        }

        [HttpPut("{id:int}/curriculum/plan")]
        public async Task<ActionResult<CurriculumResponse>> ReplaceCurriculumPlan(
            int id, [FromBody] CurriculumPlanRequest request,
            [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            return Ok(await curriculum.ReplaceStudyPlanAsync(id, request, cancellationToken));
        }

        [HttpPost("{id:int}/curriculum/assignments")]
        public async Task<ActionResult<CurriculumPlacementResponse>> CreateCurriculumAssignment(
            int id, [FromBody] CurriculumPlacementRequest request,
            [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            var placement = await curriculum.SavePlacementAsync(id, null, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, placement);
        }

        [HttpPost("{id:int}/curriculum/assignments/bulk")]
        public async Task<ActionResult<IReadOnlyList<CurriculumPlacementResponse>>> CreateCurriculumAssignmentsBulk(
            int id, [FromBody] CurriculumBulkPlacementRequest request,
            [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            var placements = await curriculum.SaveBulkPlacementsAsync(id, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, placements);
        }

        [HttpPut("{id:int}/curriculum/assignments/{assignmentId:int}")]
        public async Task<ActionResult<CurriculumPlacementResponse>> UpdateCurriculumAssignment(
            int id, int assignmentId, [FromBody] CurriculumPlacementRequest request,
            [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            return Ok(await curriculum.SavePlacementAsync(id, assignmentId, request, cancellationToken));
        }

        [HttpDelete("{id:int}/curriculum/assignments/{assignmentId:int}")]
        public async Task<IActionResult> DeleteCurriculumAssignment(
            int id, int assignmentId, [FromServices] CurriculumService curriculum, CancellationToken cancellationToken)
        {
            await curriculum.DeletePlacementAsync(id, assignmentId, cancellationToken);
            return NoContent();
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
