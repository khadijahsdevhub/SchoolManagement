using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.DTOs.Users;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Students;
using SchoolManagementASPBackend.Repositories.Users;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Services.Users
{
    public class AuthService : IAuthService
    {

        private readonly IUserRepository _userRepository;
        private readonly IStudentRepository _studentRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly SchoolDbContext _context;

        public AuthService(
       IUserRepository userRepository,
       IPasswordHasher passwordHasher,
       ITokenService tokenService,
       IStudentRepository studentRepository, SchoolDbContext context)
        {
            _userRepository = userRepository;
            _studentRepository = studentRepository;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _context = context;
        }

        public async Task<RegisterUserResponse> RegisterUserAsync(
            RegisterUserRequest request,
            CancellationToken cancellationToken)
        {

            var email = request.Email.Trim();

            var emailExists = await _userRepository.EmailExistsAsync(
                email,
                cancellationToken);

            if (emailExists)
            {
                throw new DuplicateResourceException(
                    "Email is already registered.");
            }

            var defaultRole = await _context.Roles
         .SingleOrDefaultAsync(
             r => r.Name == "SchoolAdmin",
             cancellationToken);

            if (defaultRole is null)
            {
                throw new InvalidOperationException(
                    "The default SchoolAdmin role has not been configured.");
            }

            var user = new User
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                PhoneNumber = request.PhoneNumber,
                Email = email,
                PasswordHash = _passwordHasher.HashPassword(
                    request.Password)
            };

            user.UserRoles.Add(new UserRole
            {
                Role = defaultRole,
                User = user
            });

            var createdUser = await _userRepository.CreateUserAsync(
                user,
                cancellationToken);

            return new RegisterUserResponse
            {
                Id = createdUser.Id,
                FirstName = createdUser.FirstName,
                LastName = createdUser.LastName,
                Email = createdUser.Email,
                PhoneNumber = createdUser.PhoneNumber,
                Roles = new List<string> { defaultRole.Name }
            };
        }



        public async Task<StudentResponse> RegisterStudentAsync(
            RegisterStudentRequest request,
            CancellationToken cancellationToken)
        {
            var email = request.Email.Trim();

            if (await _userRepository.EmailExistsAsync(email, cancellationToken))
            {
                throw new DuplicateResourceException(
                    "Email is already registered.");
            }

            // Validate the requested programme.
            if (!await _studentRepository.ProgrammeExistsAsync(
                request.ProgrammeId, cancellationToken))
            {
                throw new ArgumentException(
                    "The specified programme does not exist.");
            }

            // Find the actual Student role in the database.
            var studentRole = await _context.Roles
                .SingleOrDefaultAsync(
                    r => r.Name == "Student",
                    cancellationToken);

            if (studentRole is null)
            {
                throw new InvalidOperationException(
                    "The Student role has not been configured.");
            }

            // Validate admission year and level before creating the account.
            if (request.AdmissionYear < 2000 ||
                request.AdmissionYear > DateTime.UtcNow.Year)
            {
                throw new ArgumentException(
                    "Admission year must be between 2000 and the current year.");
            }

            if (request.Level < 100 ||
                request.Level > 900 ||
                request.Level % 100 != 0)
            {
                throw new ArgumentException(
                    "Level must be between 100 and 900 and a multiple of 100.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                var user = new User
                {
                    Email = email,
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    PhoneNumber = request.PhoneNumber.Trim(),
                    PasswordHash = _passwordHasher.HashPassword(
                        request.Password)
                };

                user.UserRoles.Add(new UserRole
                {
                    User = user,
                    Role = studentRole
                });

                var createdUser = await _userRepository.CreateUserAsync(
                    user, cancellationToken);

                // Reuse the existing student-profile creation logic.
                var studentRequest = new CreateStudentRequest
                {
                    UserId = createdUser.Id,
                    ProgrammeId = request.ProgrammeId,
                    AdmissionYear = request.AdmissionYear,
                    Level = request.Level
                };

                var createdStudent = await CreateStudentProfileAsync(
                    studentRequest, cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                // Return only safe response fields, never the User entity.
                return createdStudent;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }


        public async Task<LoginResponse> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken)
        {
            var email = request.Email.Trim();

            var user = await _userRepository.GetByEmailAsync(
                email,
                cancellationToken);

            if (user is null ||
                !_passwordHasher.VerifyPassword(
                    request.Password,
                    user.PasswordHash))
            {
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");
            }

            // Reject deactivated accounts before generating a JWT.
            if (!user.IsActive)
            {
                throw new UnauthorizedAccessException(
                    "This account has been deactivated. Contact the school administrator.");
            }

            // JWT generation will be added next.

            var roles = user.UserRoles
                .Select(ur => ur.Role.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var token = _tokenService.GenerateToken(
                user.Id,
                user.Email,
                roles);

            return new LoginResponse
            {
                Token = token
            };
        }

        public async Task<StudentResponse> CreateStudentProfileAsync(CreateStudentRequest request, CancellationToken cancellationToken)
        {

            if (request.AdmissionYear < 2000 || request.AdmissionYear > DateTime.UtcNow.Year)
                throw new ArgumentException("Admission year must be between 2000 and the current year.");

            if (!await _studentRepository.UserExistsAsync(request.UserId, cancellationToken))
                throw new ResourceNotFoundException($"User with ID {request.UserId} does not exist.");

            if (await _studentRepository.StudentProfileExistsAsync(request.UserId, cancellationToken))
                throw new DuplicateResourceException($"Student profile for user ID {request.UserId} already exists.");

            if (!await _studentRepository.ProgrammeExistsAsync(request.ProgrammeId, cancellationToken))
                throw new ResourceNotFoundException($"Programme with ID {request.ProgrammeId} does not exist.");

            if (request.Level < 100 || request.Level > 900 || request.Level % 100 != 0)
                throw new ArgumentException("Level must be between 100 and 900 and a multiple of 100.");

            var student = new Student
            {
                UserId = request.UserId,
                ProgrammeId = request.ProgrammeId,
                AdmissionYear = request.AdmissionYear,
                Level = request.Level
            };

            //_logger.LogInformation(
            //    "Creating student profile for user {UserId}",
            //    request.UserId);

            int id = await _studentRepository.CreateStudentAsync(
                student, cancellationToken);

            var created = await _studentRepository.GetStudentByIdAsync(
                id, cancellationToken);

            if (created == null)
            {
                throw new ResourceNotFoundException(
                    $"Created student {id} could not be retrieved.");
            }

            //_logger.LogInformation(
            //    "Student {StudentId} created with matric number {MatricNumber}",
            //    id,
            //    created.MatricNumber);

            return MapStudentResponse(created);
        }

        public Task<CurrentUserResponse?> GetCurrentUserAsync(
    int userId,
    CancellationToken cancellationToken)
        {
            return _context.Set<User>()
                .Where(user => user.Id == userId && user.IsActive)
                .Select(user => new CurrentUserResponse
                {
                    FirstName = user.FirstName,
                    LastName = user.LastName
                })
                .SingleOrDefaultAsync(cancellationToken);
        }

        public StudentResponse MapStudentResponse(Student student)
        {
            // Mapping Student to Student response
            return new StudentResponse
            {
                Id = student.Id,
                UserId = student.UserId,
                MatricNumber = student.MatricNumber,
                Level = student.Level,
                ProgrammeId = student.ProgrammeId,
                ProgrammeName = student.Programme.Name,
                FirstName = student.User.FirstName,
                LastName = student.User.LastName,
                Email = student.User.Email,

            };

        }


    }
}
