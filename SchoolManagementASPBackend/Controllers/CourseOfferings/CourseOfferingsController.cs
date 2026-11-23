using Microsoft.AspNetCore.Authorization;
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
        public async Task<ActionResult<CourseOfferingPaginationResponse>> GetAll([FromQuery] PageQuery pageQuery, CancellationToken cancellationToken)
        {
            var courseOfferings = await _service.GetAllCourseOfferingsAsync(pageQuery, cancellationToken);
            return Ok(courseOfferings);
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
