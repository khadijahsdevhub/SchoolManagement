using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.Services.CourseOfferings;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers.CourseOfferings
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class CourseOfferingsController : ControllerBase
    {
        private readonly ICourseOfferingService _service;
        public CourseOfferingsController(ICourseOfferingService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<ActionResult<CourseOfferingResponse>> Create(
            [FromBody] CourseOfferingRequest request,
            CancellationToken cancellationToken)
        {
            var courseOffering = await _service.CreateCourseOfferingAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = courseOffering.Id },
                courseOffering);
        }

        [HttpGet]
        public async Task<ActionResult<CourseOfferingPaginationResponse>> GetAll(
            [FromQuery] PageQuery pageQuery, CancellationToken cancellationToken,
            [FromQuery, Range(1, int.MaxValue)] int? courseId,
            [FromQuery, Range(1, int.MaxValue)] int? academicSessionId,
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromQuery, Range(1, int.MaxValue)] int? departmentId,
            [FromQuery, Range(1, int.MaxValue)] int? teacherId,
            [FromQuery] string? searchTerm,
            [FromQuery, Range(1, int.MaxValue)] int? programmeId)
        {
            var courseOfferings = await _service.GetAllCourseOfferingsAsync(pageQuery, cancellationToken,
                courseId, academicSessionId, semesterId, departmentId, teacherId, searchTerm, programmeId);
            return Ok(courseOfferings);
        }

        [HttpGet("curriculum")]
        public async Task<ActionResult<CurriculumOfferingSlotResponse>> GetCurriculumSlot(
            [FromQuery] CurriculumOfferingSlotRequest request, [FromServices] CurriculumOfferingService service,
            CancellationToken cancellationToken)
        {
            return Ok(await service.GetSlotAsync(request, cancellationToken));
        }

        [HttpPost("bulk")]
        public async Task<ActionResult<IReadOnlyList<CourseOfferingResponse>>> CreateBulk(
            [FromBody] BulkCourseOfferingRequest request, [FromServices] CurriculumOfferingService service,
            CancellationToken cancellationToken)
        {
            var created = await service.CreateBulkAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        [HttpGet("overview")]
        public async Task<ActionResult<CourseOfferingOverviewResponse>> GetOverview(
            [FromQuery, Range(1, int.MaxValue)] int? academicSessionId,
            [FromQuery, Range(1, int.MaxValue)] int? semesterId,
            [FromQuery, Range(1, int.MaxValue)] int? departmentId,
            CancellationToken cancellationToken)
        {
            var scope = new CourseOfferingOverviewScope(academicSessionId, semesterId, departmentId);
            return Ok(await _service.GetOverviewAsync(scope, cancellationToken));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CourseOfferingResponse>> GetById(int id, CancellationToken cancellationToken)
        {
            var courseOffering = await _service.GetCourseOfferingByIdAsync(id, cancellationToken);
            return Ok(courseOffering);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<CourseOfferingResponse>> Update(
            int id,
            [FromBody] CourseOfferingRequest request,
            CancellationToken cancellationToken)
        {
            var courseOffering = await _service.UpdateCourseOfferingAsync(id, request, cancellationToken);
            return Ok(courseOffering);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteCourseOfferingAsync(id, cancellationToken);
            return NoContent();
        }

    }
}
