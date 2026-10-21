using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Services.Users;
using SchoolManagementASPBackend.StudentApi.Data;
using System.Security.Cryptography;
using System.Text;

namespace SchoolManagementASPBackend.Services.Teachers
{
    public class TeacherInvitationService : ITeacherInvitationService
    {
        private readonly SchoolDbContext _context;
        private readonly IPasswordHasher _passwordHasher;

        public TeacherInvitationService(SchoolDbContext context, IPasswordHasher passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<TeacherInvitationResponse> CreateInvitationAsync(CreateTeacherInvitationRequest request, int createdByUserId,
        CancellationToken cancellationToken)
        {
            var email = request.Email.Trim().ToLowerInvariant();

            var departmentExists = await _context.Departments.AnyAsync(d => d.Id == request.DepartmentId, cancellationToken);

            if (!departmentExists)
            {
                throw new ArgumentException("The specified department does not exist.");
            }

            var emailAlreadyRegistered = await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);

            if (emailAlreadyRegistered)
            {
                throw new InvalidOperationException("A user with this email address is already registered.");
            }

            var tokenBytes = RandomNumberGenerator.GetBytes(32);
            var token = Convert.ToBase64String(tokenBytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            var tokenHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(token)));

            var now = DateTime.UtcNow;

            var invitation = new TeacherInvitation
            {
                Email = email,
                DepartmentId = request.DepartmentId,
                TokenHash = tokenHash,
                ExpiresAtUtc = now.AddHours(request.ValidityHours),
                CreatedByUserId = createdByUserId,
                CreatedAtUtc = now
            };

            _context.TeacherInvitations.Add(invitation);

            await _context.SaveChangesAsync(cancellationToken);

            return new TeacherInvitationResponse
            {
                Id = invitation.Id,
                Email = invitation.Email,
                DepartmentId = invitation.DepartmentId,
                ExpiresAtUtc = invitation.ExpiresAtUtc,
                Token = token
            };
        }

        public async Task<RegisterTeacherResponse> RegisterTeacherAsync (RegisterTeacherRequest request, CancellationToken cancellationToken)
        {
          
            var tokenHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {

                var now = DateTime.UtcNow;

                // Atomically claim the invitation only if it is valid,
                // unexpired, and has not already been used.
                var claimed = await _context.TeacherInvitations
                    .Where(i =>
                        i.TokenHash == tokenHash &&
                        i.UsedAtUtc == null &&
                        i.ExpiresAtUtc > now)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            i => i.UsedAtUtc,
                            (DateTime?)now),
                        cancellationToken);

                if (claimed != 1)
                {
                    throw new InvalidOperationException(
                        "The invitation is invalid, expired, or has already been used.");
                }

                // Reload the invitation after claiming it.
                var invitation = await _context.TeacherInvitations
                    .SingleAsync(
                        i => i.TokenHash == tokenHash,
                        cancellationToken);


                if (invitation is null)
                {
                    throw new ArgumentException("The invitation token is invalid.");
                }

             
                var email = invitation.Email.Trim().ToLowerInvariant();

                var emailExists = await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);

                if (emailExists)
                {
                    throw new DuplicateEmailException("This email address is already registered.");
                }

                var teacherRole = await _context.Roles.SingleOrDefaultAsync(r => r.Name == "Teacher", cancellationToken);
                if (teacherRole is null)
                {
                    throw new InvalidOperationException(
                        "The Teacher role has not been configured.");
                }

                // 6. Create the user with the existing password hasher.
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
                    Role = teacherRole
                });

                _context.Users.Add(user);

                await _context.SaveChangesAsync(cancellationToken);

                // 7. Create the teacher profile using the invitation's department.
                var teacher = new Teacher
                {
                    UserId = user.Id,
                    DepartmentId = invitation.DepartmentId
                };

                _context.Teachers.Add(teacher);

                // 8. Mark the invitation as used.
                invitation.UsedAtUtc = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                // 9. Commit all changes together.
                await transaction.CommitAsync(cancellationToken);

                return new RegisterTeacherResponse
                {
                    UserId = user.Id,
                    TeacherId = teacher.Id,
                    Email = user.Email,
                    DepartmentId = teacher.DepartmentId
                };
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

    }
}
