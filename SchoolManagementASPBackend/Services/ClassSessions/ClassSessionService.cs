using SchoolManagementASPBackend.DTOs.ClassSessions;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.ClassSessions;
using System.Security.Claims;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.ClassSessions
{
    public class ClassSessionService : IClassSessionService
    {
        private readonly IClassSessionRepository _repository;

        public ClassSessionService(IClassSessionRepository repository)
        {
            _repository = repository;
        }

        public async Task<ClassSessionResponse> CreateAsync(
            ClassSessionRequest request,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            ValidateRequest(request);

            await ValidateCourseOfferingAsync(
                request.CourseOfferingId, cancellationToken);

            await EnsureCanManageAsync(
                request.CourseOfferingId, user, cancellationToken);

            await ValidateScheduleAsync(
                request.CourseOfferingId,
                request.StartTime,
                request.EndTime,
                null,
                cancellationToken);

            var session = new ClassSession
            {
                Topic = request.Topic.Trim(),
                Description = request.Description.Trim(),
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                CourseOfferingId = request.CourseOfferingId
            };

            var created = await _repository.CreateAsync(
                session, cancellationToken);

            return MapToResponse(created);
        }

        public async Task<ClassSessionPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            int? courseOfferingId,
            DateTime? from,
            DateTime? to,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            if (courseOfferingId.HasValue && courseOfferingId.Value <= 0)
                throw new InvalidResourceIdException(
                    "CourseOfferingId must be greater than zero.");

            if (from.HasValue) ValidateUtc(from.Value);
            if (to.HasValue) ValidateUtc(to.Value);

            if (from.HasValue && to.HasValue && to.Value <= from.Value)
                throw new ArgumentException(
                    "The 'to' date must be later than 'from'.");

            var isAdmin = user.IsInRole("SchoolAdmin");
            var canViewAsTeacher = user.IsInRole("Teacher");
            var canViewAsStudent = user.IsInRole("Student");
            var userId = isAdmin ? 0 : GetUserId(user);

            var (items, count) = await _repository.GetAllAsync(
                pageQuery, courseOfferingId, from, to, isAdmin,
                canViewAsTeacher, canViewAsStudent, userId, cancellationToken);

            var response = new ClassSessionPaginationResponse
            {
                ClassSessions = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<ClassSessionResponse> GetByIdAsync(
            int id,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            ValidateId(id);

            var session = await GetRequiredAsync(id, cancellationToken);

            await EnsureCanViewAsync(
                session.CourseOfferingId, user, cancellationToken);

            return MapToResponse(session);
        }

        public async Task<ClassSessionResponse> UpdateAsync(
            int id,
            ClassSessionRequest request,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            ValidateId(id);
            ValidateRequest(request);

            var existing = await GetRequiredAsync(id, cancellationToken);

            await EnsureCanManageAsync(
                existing.CourseOfferingId, user, cancellationToken);

            await ValidateCourseOfferingAsync(
                request.CourseOfferingId, cancellationToken);

            await EnsureCanManageAsync(
                request.CourseOfferingId, user, cancellationToken);

            if (existing.CourseOfferingId != request.CourseOfferingId &&
                await _repository.HasAttendancesAsync(id, cancellationToken))
            {
                throw new ArgumentException(
                    "Cannot change the Course Offering of a session with attendance.");
            }

            await ValidateScheduleAsync(
                request.CourseOfferingId,
                request.StartTime,
                request.EndTime,
                id,
                cancellationToken);

            existing.Topic = request.Topic.Trim();
            existing.Description = request.Description.Trim();
            existing.StartTime = request.StartTime;
            existing.EndTime = request.EndTime;
            existing.CourseOfferingId = request.CourseOfferingId;

            var updated = await _repository.UpdateAsync(
                existing, cancellationToken);

            return MapToResponse(updated);
        }

        public async Task DeleteAsync(
            int id,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            ValidateId(id);

            var session = await GetRequiredAsync(id, cancellationToken);

            await EnsureCanManageAsync(
                session.CourseOfferingId, user, cancellationToken);

            if (await _repository.HasAttendancesAsync(
                id, cancellationToken))
            {
                throw new ArgumentException(
                    "Cannot delete a session with recorded attendance.");
            }

            await _repository.DeleteAsync(session, cancellationToken);
        }

        private async Task<ClassSession> GetRequiredAsync(
            int id, CancellationToken cancellationToken)
        {
            return await _repository.GetByIdAsync(id, cancellationToken)
                ?? throw new ResourceNotFoundException(
                    $"Class Session with ID {id} was not found.");
        }

        private async Task ValidateCourseOfferingAsync(
            int id, CancellationToken cancellationToken)
        {
            if (id <= 0)
                throw new InvalidResourceIdException(
                    "CourseOfferingId must be greater than zero.");

            if (!await _repository.CourseOfferingExistsAsync(
                id, cancellationToken))
            {
                throw new ResourceNotFoundException(
                    $"Course Offering with ID {id} was not found.");
            }
        }

        private async Task ValidateScheduleAsync(
            int courseOfferingId,
            DateTime start,
            DateTime end,
            int? excludeId,
            CancellationToken cancellationToken)
        {
            var teacherId = await _repository.GetTeacherIdAsync(
                courseOfferingId, cancellationToken);

            if (!teacherId.HasValue)
                throw new ResourceNotFoundException(
                    "The assigned teacher was not found.");

            if (await _repository.HasSchedulingConflictAsync(
                teacherId.Value, start, end, excludeId, cancellationToken))
            {
                throw new DuplicateResourceException(
                    "The teacher already has a class session during this time.");
            }
        }


        private async Task EnsureCanManageAsync(
    int courseOfferingId,
    ClaimsPrincipal user,
    CancellationToken cancellationToken)
        {
            if (user.IsInRole("SchoolAdmin"))
                return;

            if (!user.IsInRole("Teacher"))
            {
                throw new ForbiddenAccessException(
                    "You cannot manage class sessions.");
            }

            var userId = GetUserId(user);

            var isAssignedTeacher =
                await _repository.IsAssignedTeacherAsync(
                    courseOfferingId,
                    userId,
                    cancellationToken);

            if (!isAssignedTeacher)
            {
                throw new ForbiddenAccessException(
                    "You are not assigned to this Course Offering.");
            }
        }

        private async Task<bool> IsAssignedTeacherAsync(
            int courseOfferingId,
            int userId,
            CancellationToken cancellationToken)
        {
            return await _repository.IsAssignedTeacherAsync(
                courseOfferingId, userId, cancellationToken);
        }

        private async Task<bool> CanViewAsync(
            int courseOfferingId,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            if (user.IsInRole("SchoolAdmin")) return true;

            var userId = GetUserId(user);

            if (user.IsInRole("Teacher") &&
                await IsAssignedTeacherAsync(
                    courseOfferingId, userId, cancellationToken))
                return true;

            if (user.IsInRole("Student") &&
                await _repository.IsStudentEnrolledAsync(
                    userId, courseOfferingId, cancellationToken))
                return true;

            return false;
        }

        private async Task EnsureCanViewAsync(
            int courseOfferingId,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            if (!await CanViewAsync(
                courseOfferingId, user, cancellationToken))
            {
                throw new UnauthorizedAccessException(
                    "You cannot access this class session.");
            }
        }

        private static int GetUserId(ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(value, out var id) || id <= 0)
                throw new UnauthorizedAccessException(
                    "Invalid authenticated user.");

            return id;
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
                throw new InvalidResourceIdException(
                    "Class Session ID must be greater than zero.");
        }

        private static void ValidateUtc(DateTime value)
        {
            if (value.Kind != DateTimeKind.Utc)
                throw new ArgumentException(
                    "Session dates must be supplied in UTC.");
        }

        private static void ValidateRequest(ClassSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Topic))
                throw new ArgumentException("Topic is required.");

            if (string.IsNullOrWhiteSpace(request.Description))
                throw new ArgumentException("Description is required.");

            if (request.Topic.Trim().Length > 200 ||
                request.Description.Trim().Length > 500)
                throw new ArgumentException(
                    "Topic or description exceeds the allowed length.");

            ValidateUtc(request.StartTime);
            ValidateUtc(request.EndTime);

            if (request.EndTime <= request.StartTime)
                throw new ArgumentException(
                    "EndTime must be later than StartTime.");
        }

        private static ClassSessionResponse MapToResponse(
            ClassSession session)
        {
            return new ClassSessionResponse
            {
                Id = session.Id,
                Topic = session.Topic,
                Description = session.Description,
                StartTime = DateTime.SpecifyKind(
                    session.StartTime, DateTimeKind.Utc),
                EndTime = DateTime.SpecifyKind(
                    session.EndTime, DateTimeKind.Utc),
                CourseOfferingId = session.CourseOfferingId,
                CourseName = session.CourseOffering.Course.Name,
                TeacherName =
                    session.CourseOffering.Teacher.User.FirstName + " " +
                    session.CourseOffering.Teacher.User.LastName,
                SemesterName = session.CourseOffering.Semester.Name
            };
        }
    }
}