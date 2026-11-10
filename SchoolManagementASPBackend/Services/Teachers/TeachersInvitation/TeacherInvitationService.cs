using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Services.Teachers.TeachersInvitation;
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
                        i.Status == TeacherInvitationStatus.Pending &&
                        i.UsedAtUtc == null &&
                        i.ExpiresAtUtc > now)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            i => i.UsedAtUtc,
                            (DateTime?)now)
                         .SetProperty(i => i.Status, TeacherInvitationStatus.Accepted),
                        cancellationToken);

                if (claimed != 1)
                {
                    throw new InvalidResourceIdException(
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
                    throw new DuplicateResourceException("This email address is already registered.");
                }

                var teacherRole = await _context.Roles.SingleOrDefaultAsync(r => r.Name == "Teacher", cancellationToken);
                if (teacherRole is null)
                {
                    throw new InvalidResourceIdException(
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


        public async Task<IReadOnlyList<TeacherInvitationListItemResponse>>
    GetInvitationsAsync(
        string? status = null,
        CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            TeacherInvitationStatus? requestedStatus = null;

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!Enum.TryParse<TeacherInvitationStatus>(
                        status, true, out var parsedStatus)
                    || !Enum.IsDefined(parsedStatus))
                {
                    throw new ArgumentException(
                        "Invalid invitation status. Use Pending, Accepted, Expired, or Revoked.");
                }

                requestedStatus = parsedStatus;
            }

            var query = _context.TeacherInvitations
                .AsNoTracking()
                .Include(i => i.Department)
                .AsQueryable();

            if (requestedStatus.HasValue)
            {
                query = requestedStatus.Value switch
                {
                    TeacherInvitationStatus.Pending =>
                        query.Where(i =>
                            i.Status == TeacherInvitationStatus.Pending &&
                            i.ExpiresAtUtc > now),

                    TeacherInvitationStatus.Accepted =>
                        query.Where(i =>
                            i.Status == TeacherInvitationStatus.Accepted),

                    TeacherInvitationStatus.Expired =>
                        query.Where(i =>
                            i.Status == TeacherInvitationStatus.Expired ||
                            (i.Status == TeacherInvitationStatus.Pending &&
                             i.ExpiresAtUtc <= now)),

                    TeacherInvitationStatus.Revoked =>
                        query.Where(i =>
                            i.Status == TeacherInvitationStatus.Revoked),

                    _ => query
                };
            }

            var invitations = await query
                .OrderByDescending(i => i.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            return invitations
                .Select(i => MapInvitation(i, now))
                .ToList();
        }

        public async Task<TeacherInvitationListItemResponse>
    GetInvitationByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
        {
            var invitation = await _context.TeacherInvitations
                .AsNoTracking()
                .Include(i => i.Department)
                .SingleOrDefaultAsync(
                    i => i.Id == id,
                    cancellationToken);

            if (invitation is null)
            {
                throw new ResourceNotFoundException($"Teacher invitation with ID {id} was not found.");
            }

            return MapInvitation(invitation, DateTime.UtcNow);
        }

        public async Task<TeacherInvitationListItemResponse>
    RevokeInvitationAsync(
        int id,
        CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var affected = await _context.TeacherInvitations
                .Where(i =>
                    i.Id == id &&
                    i.Status == TeacherInvitationStatus.Pending &&
                    i.UsedAtUtc == null &&
                    i.ExpiresAtUtc > now)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        i => i.Status,
                        TeacherInvitationStatus.Revoked),
                    cancellationToken);

            if (affected == 0)
            {
                var exists = await _context.TeacherInvitations
                    .AnyAsync(i => i.Id == id, cancellationToken);

                if (!exists)
                {
                    throw new ResourceNotFoundException($"Teacher invitation with ID {id} was not found.");
                }

                throw new ArgumentException(
                    "Only pending, unexpired invitations can be revoked.");
            }

            return await GetInvitationByIdAsync(id, cancellationToken);
        }

        public async Task<TeacherInvitationResponse>
    ResendInvitationAsync(
        int id,
        int createdByUserId,
        CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                var invitation = await _context.TeacherInvitations
                    .SingleOrDefaultAsync(
                        i => i.Id == id,
                        cancellationToken);

                if (invitation is null)
                {
                    throw new ResourceNotFoundException($"Teacher invitation with ID {id} was not found.");
                }

                if (invitation.Status == TeacherInvitationStatus.Accepted
                    || invitation.Status == TeacherInvitationStatus.Revoked)
                {
                    throw new ArgumentException(
                        "Accepted or revoked invitations cannot be resent.");
                }

                var now = DateTime.UtcNow;

                if (invitation.Status == TeacherInvitationStatus.Pending)
                {
                    invitation.Status =
                        invitation.ExpiresAtUtc <= now
                            ? TeacherInvitationStatus.Expired
                            : TeacherInvitationStatus.Revoked;
                }

                var replacement = await CreateInvitationRecordAsync(
                    invitation.Email,
                    invitation.DepartmentId,
                    24,
                    createdByUserId,
                    cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return replacement;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        //helpers

        private static TeacherInvitationListItemResponse MapInvitation(
    TeacherInvitation invitation,
    DateTime now)
        {
            var status = invitation.Status;

            if (status == TeacherInvitationStatus.Pending
                && invitation.ExpiresAtUtc <= now)
            {
                status = TeacherInvitationStatus.Expired;
            }

            return new TeacherInvitationListItemResponse
            {
                Id = invitation.Id,
                Email = invitation.Email,
                DepartmentId = invitation.DepartmentId,
                DepartmentName = invitation.Department.Name,
                CreatedAtUtc = invitation.CreatedAtUtc,
                ExpiresAtUtc = invitation.ExpiresAtUtc,
                AcceptedAtUtc = invitation.UsedAtUtc,
                Status = status.ToString()
            };
        }

        private async Task<TeacherInvitationResponse>
            CreateInvitationRecordAsync(
                string email,
                int departmentId,
                int validityHours,
                int createdByUserId,
                CancellationToken cancellationToken)
        {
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
                Email = email.Trim().ToLowerInvariant(),
                DepartmentId = departmentId,
                TokenHash = tokenHash,
                ExpiresAtUtc = now.AddHours(validityHours),
                CreatedByUserId = createdByUserId,
                CreatedAtUtc = now,
                Status = TeacherInvitationStatus.Pending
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
    }
}
