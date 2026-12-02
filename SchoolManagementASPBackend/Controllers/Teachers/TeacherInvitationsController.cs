using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Services.Teachers.TeachersInvitation;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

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


        [HttpGet]
        public async Task<ActionResult<TeacherInvitationPaginationResponse>> GetInvitationsAsync(
            [FromQuery] PageQuery pageQuery,
            [FromQuery] string? status,
            CancellationToken cancellationToken)
        {
            var invitations = await _service.GetInvitationsAsync(
                pageQuery, status, cancellationToken);

            return Ok(invitations);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TeacherInvitationListItemResponse>> GetInvitationByIdAsync( int id,
                CancellationToken cancellationToken)
        {
            var invitation = await _service.GetInvitationByIdAsync(
                id, cancellationToken);

            return Ok(invitation);
        }

        [HttpPost("{id:int}/revoke")]
        public async Task<ActionResult<TeacherInvitationListItemResponse>> RevokeInvitationAsync( int id,
                CancellationToken cancellationToken)
        {
            var invitation = await _service.RevokeInvitationAsync(
                id, cancellationToken);

            return Ok(invitation);
        }

        [HttpPost("{id:int}/resend")]
        public async Task<ActionResult<TeacherInvitationResponse>> ResendInvitationAsync( int id,
                CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out var createdByUserId))
            {
                return Unauthorized();
            }

            var invitation = await _service.ResendInvitationAsync(
                id, createdByUserId, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, invitation);
        }

    }
}
