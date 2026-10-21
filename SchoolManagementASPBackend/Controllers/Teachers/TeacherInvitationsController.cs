using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Services.Teachers;
using System.Security.Claims;

namespace SchoolManagementASPBackend.Controllers.Teachers
{ 
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "SchoolAdmin")]
    public class TeacherInvitationsController: ControllerBase
    {
        private readonly ITeacherInvitationService _service ;

        public TeacherInvitationsController(ITeacherInvitationService service)
        {
            _service = service;
        }

       
        [HttpPost]
        public async Task<ActionResult<TeacherInvitationResponse>> CreateInvitationAsync([FromBody] CreateTeacherInvitationRequest request, CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out var createdByUserId))
            {
                return Unauthorized();
            }

            var response = await _service.CreateInvitationAsync(
          request, createdByUserId, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, response);
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<ActionResult<RegisterTeacherRequest>> RegisterTeacherAsync([FromBody] RegisterTeacherRequest request, CancellationToken cancellationToken)
        {
            var response = await _service.RegisterTeacherAsync(request, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, response);
        }

         

    }
}
