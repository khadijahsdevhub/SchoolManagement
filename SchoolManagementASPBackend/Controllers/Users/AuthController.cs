using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.DTOs.Users;
using SchoolManagementASPBackend.Services.Users;
using System.Security.Claims;

namespace SchoolManagementASPBackend.Controllers.Users
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {

        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register/user")]
        public async Task<ActionResult<RegisterUserResponse>> Register(
            RegisterUserRequest request)
        {
            var response = await _authService.RegisterUserAsync(
                request,
                HttpContext.RequestAborted);

            return Ok(response);
        }


        [AllowAnonymous]
        [HttpPost("register/student")]
        public async Task<ActionResult<StudentResponse>> RegisterStudent(
            RegisterStudentRequest request)
        {
            var response = await _authService.RegisterStudentAsync(
                request,
                HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(RegisterStudent),
                new { id = response.Id },
                response);
        }


        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login(
            LoginRequest request)
        {
            var response = await _authService.LoginAsync(
                request,
                HttpContext.RequestAborted);

            return Ok(response);
        }

        [Authorize(Roles = "Student")]
        [HttpGet("role-test")]
        public IActionResult RoleTest()
        {
            return Ok(new
            {
                Message = "You have the required role."
            });
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            return Ok(new
            {
                Username = User.Identity?.Name,
                IsAuthenticated = User.Identity?.IsAuthenticated,
                Role = User.FindFirstValue(ClaimTypes.Role),
                Permission = User.FindFirstValue("permission")
            });
        }
    }
}
