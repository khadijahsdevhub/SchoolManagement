using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.ClassSessions;
using SchoolManagementASPBackend.Services.ClassSessions;

namespace SchoolManagementASPBackend.Controllers.ClassSessions
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ClassSessionsController : ControllerBase
    {
        private readonly IClassSessionService _service;

        public ClassSessionsController(IClassSessionService service)
        {
            _service = service;
        }

        [Authorize(Roles = "SchoolAdmin,Teacher")]
        [HttpPost]
        public async Task<ActionResult<ClassSessionResponse>> Create(
            [FromBody] ClassSessionRequest request)
        {
            var response = await _service.CreateAsync(
                request, User, HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.Id },
                response);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ClassSessionResponse>>>
            GetAll(
                [FromQuery] int? courseOfferingId,
                [FromQuery] DateTime? from,
                [FromQuery] DateTime? to)
        {
            var response = await _service.GetAllAsync(
                courseOfferingId,
                from,
                to,
                User,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ClassSessionResponse>> GetById(
            int id)
        {
            var response = await _service.GetByIdAsync(
                id, User, HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin,Teacher")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ClassSessionResponse>> Update(
            int id,
            [FromBody] ClassSessionRequest request)
        {
            var response = await _service.UpdateAsync(
                id, request, User, HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "SchoolAdmin,Teacher")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(
                id, User, HttpContext.RequestAborted);

            return NoContent();
        }
    }
}