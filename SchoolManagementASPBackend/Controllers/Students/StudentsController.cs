using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.Services.Students;

namespace SchoolManagementASPBackend.Controllers.Students
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentsController : ControllerBase
    {
        private readonly IStudentService _service;

        public StudentsController(IStudentService service)
        {
            _service = service;
        }


        [Authorize(Policy = "CanManageStudents")]
        [HttpPost]
        public async Task<ActionResult<StudentResponse>> CreateStudent([FromBody]
       CreateStudentRequest request)
        {
            var response = await _service.CreateStudentAsync(
           request,
           HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetStudentById),
                new { id = response.Id },
                response);

        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<StudentResponse>> GetStudentById(int id)
        {
            var response = await _service.GetStudentByIdAsync(
            id,
            HttpContext.RequestAborted);

            if (response is null)
            {
                return NotFound();
            }

            return Ok(response);
        }

        [Authorize(Policy = "CanManageStudents")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<StudentResponse>> UpdateStudent(int id, [FromBody] CreateStudentRequest request)
        {
            var response = await _service.UpdateStudentAsync(
            id,
            request,
            HttpContext.RequestAborted);
            return Ok(response);
        }

        [Authorize]
        [HttpGet]
        public async Task<ActionResult<StudentPaginationResponse>> GetStudents(
        [FromQuery] StudentQueryParameters parameters)
        {
            var response = await _service.GetStudentsAsync(
                parameters,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        //    [Authorize(Policy = "CanManageStudents")]
        //    [HttpDelete("{id}")]
        //    public async Task<IActionResult> DeleteStudent(
        //int id)
        //    {
        //        // existing delete logic
        //    }
    }
}
