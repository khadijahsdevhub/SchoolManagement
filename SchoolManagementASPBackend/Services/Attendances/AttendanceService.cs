using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Attendances;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Students;

namespace SchoolManagementASPBackend.Services.Attendances
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IAttendanceRepository _repository;

        public AttendanceService(IAttendanceRepository repository)
        {
            _repository = repository;
        }

        internal static string ValidateStatus(string? status)
        {
            var normalized = status?.Trim();

            if (string.IsNullOrWhiteSpace(normalized))
                throw new ArgumentException(
                    "Attendance status is required.");

            if (normalized.Equals("Present",
                StringComparison.OrdinalIgnoreCase))
                return "Present";

            if (normalized.Equals("Absent",
                StringComparison.OrdinalIgnoreCase))
                return "Absent";

            if (normalized.Equals("Late",
                StringComparison.OrdinalIgnoreCase))
                return "Late";

            throw new ArgumentException(
                "Status must be Present, Absent, or Late.");
        }

        private static AttendanceResponse MapToResponse(
            Attendance attendance)
        {
            return new AttendanceResponse
            {
                Id = attendance.Id,
                StudentId = attendance.StudentId,
                StudentName =
                    $"{attendance.Student.User.FirstName} " +
                    $"{attendance.Student.User.LastName}",
                ClassSessionId = attendance.ClassSessionId,
                ClassTopic = attendance.ClassSession.Topic,
                ClassStartTime = attendance.ClassSession.StartTime,
                Status = attendance.Status
            };
        }

        private async Task<ClassSession> RequireSessionAsync(
            int classSessionId, CancellationToken ct)
        {
            if (classSessionId <= 0)
                throw new InvalidResourceIdException(
                    "Invalid class session ID.");

            return await _repository.GetClassSessionAsync(
                classSessionId, ct)
                ?? throw new ResourceNotFoundException(
                    "Class session not found.");
        }

        private async Task AuthorizeTeacherAsync(
            ClassSession session,
            int userId,
            bool isAdmin,
            CancellationToken ct)
        {
            if (isAdmin)
                return;

            var teacherId =
                await _repository.GetTeacherIdByUserIdAsync(
                    userId, ct);

            if (!teacherId.HasValue ||
                session.CourseOffering.TeacherId != teacherId.Value)
            {
                throw new UnauthorizedAccessException(
                    "You are not assigned to this class.");
            }
        }

        private async Task ValidateEnrollmentAsync(
            int studentId,
            int courseOfferingId,
            CancellationToken ct)
        {
            if (studentId <= 0)
                throw new InvalidResourceIdException(
                    "Invalid student ID.");

            if (await _repository.GetStudentAsync(
                studentId, ct) is null)
            {
                throw new ResourceNotFoundException(
                    "Student not found.");
            }

            if (!await _repository.IsEnrolledAsync(
                studentId, courseOfferingId, ct))
            {
                throw new ArgumentException(
                    "Student is not enrolled in this course offering.");
            }
        }

        public async Task<AttendanceResponse> MarkAsync(
            AttendanceRequest request,
            int userId,
            bool isAdmin,
            CancellationToken ct)
        {
            var status = ValidateStatus(request.Status);
            var session = await RequireSessionAsync(
                request.ClassSessionId, ct);

            await AuthorizeTeacherAsync(
                session, userId, isAdmin, ct);

            await ValidateEnrollmentAsync(
                request.StudentId,
                session.CourseOfferingId, ct);

            var existing =
                await _repository.GetByStudentAndSessionAsync(
                    request.StudentId,
                    request.ClassSessionId, ct);

            if (existing is not null)
                throw new DuplicateResourceException(
                    "Attendance has already been recorded.");

            var attendance = new Attendance
            {
                StudentId = request.StudentId,
                ClassSessionId = request.ClassSessionId,
                Status = status
            };

            await _repository.AddAsync(attendance, ct);

            var saved = await _repository.GetByIdAsync(
                attendance.Id, ct);

            return MapToResponse(saved!);
        }

        public async Task<IReadOnlyList<AttendanceResponse>> MarkBulkAsync(
                BulkAttendanceRequest request,
                int userId,
                bool isAdmin,
                CancellationToken ct)
        {
            if (request.Attendances is null ||
                request.Attendances.Count == 0)
            {
                throw new ArgumentException(
                    "At least one attendance record is required.");
            }

            var session = await RequireSessionAsync(
                request.ClassSessionId, ct);

            await AuthorizeTeacherAsync(
                session, userId, isAdmin, ct);

            var duplicateIds = request.Attendances
                .GroupBy(a => a.StudentId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateIds.Count > 0)
                throw new DuplicateResourceException(
                    "The request contains duplicate student IDs.");

            var records = new List<Attendance>();

            foreach (var item in request.Attendances)
            {
                var status = ValidateStatus(item.Status);

                await ValidateEnrollmentAsync(
                    item.StudentId,
                    session.CourseOfferingId, ct);

                var existing =
                    await _repository.GetByStudentAndSessionAsync(
                        item.StudentId,
                        request.ClassSessionId, ct);

                if (existing is not null)
                    throw new DuplicateResourceException(
                        $"Attendance already exists for student " +
                        $"{item.StudentId}.");

                records.Add(new Attendance
                {
                    StudentId = item.StudentId,
                    ClassSessionId = request.ClassSessionId,
                    Status = status
                });
            }

            await _repository.AddRangeAsync(records, ct);

            var saved = await _repository.GetByClassSessionAsync(
                request.ClassSessionId, ct);

            var createdIds = records
                .Select(a => a.Id)
                .ToHashSet();

            return saved
                .Where(a => createdIds.Contains(a.Id))
                .Select(MapToResponse)
                .ToList();
        }

        public async Task<AttendanceResponse> UpdateAsync(
            int id,
            string status,
            int userId,
            bool isAdmin,
            CancellationToken ct)
        {
            if (id <= 0)
                throw new InvalidResourceIdException(
                    "Invalid attendance ID.");

            var normalizedStatus = ValidateStatus(status);

            var attendance = await _repository.GetByIdAsync(
                id, ct)
                ?? throw new ResourceNotFoundException(
                    "Attendance record not found.");

            var session = await RequireSessionAsync(
                attendance.ClassSessionId, ct);

            await AuthorizeTeacherAsync(
                session, userId, isAdmin, ct);

            await _repository.UpdateStatusAsync(attendance, normalizedStatus, ct);

            return MapToResponse(attendance);
        }

        public async Task<AttendancePaginationResponse> GetByClassSessionAsync(
                PageQuery pageQuery,
                int classSessionId,
                int userId,
                bool isAdmin,
                CancellationToken ct)
        {
            var session = await RequireSessionAsync(
                classSessionId, ct);

            await AuthorizeTeacherAsync(
                session, userId, isAdmin, ct);

            var (items, count) = await _repository.GetByClassSessionPageAsync(pageQuery, classSessionId, ct);

            var response = new AttendancePaginationResponse
            {
                Attendances = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<AttendancePaginationResponse> GetMyAttendanceAsync(
                PageQuery pageQuery,
                int userId, CancellationToken ct)
        {
            var studentId =
                await _repository.GetStudentIdByUserIdAsync(
                    userId, ct);

            if (!studentId.HasValue)
                throw new ResourceNotFoundException(
                    "Student profile not found.");

            var (items, count) = await _repository.GetByStudentAsync(pageQuery, studentId.Value, ct);

            var response = new AttendancePaginationResponse
            {
                Attendances = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<StudentAttendancePage> GetStudentAttendanceAsync(
            int studentId, PageQuery pageQuery, int? academicSessionId, int? semesterId, int? courseId,
            CancellationToken cancellationToken)
        {
            if (studentId <= 0)
                throw new InvalidResourceIdException("Student ID must be greater than zero.");
            if (await _repository.GetStudentAsync(studentId, cancellationToken) is null)
                throw new ResourceNotFoundException("Student not found.");

            var (items, count, statusCounts) = await _repository.GetStudentAttendanceAsync(
                studentId, pageQuery, academicSessionId, semesterId, courseId, cancellationToken);
            var response = new StudentAttendancePage
            {
                Attendances = items.Select(attendance =>
                {
                    var session = attendance.ClassSession;
                    var course = session.CourseOffering.Course;
                    return new StudentAttendanceItem(
                        attendance.Id, attendance.StudentId, session.Id, session.Topic,
                        DateTime.SpecifyKind(session.StartTime, DateTimeKind.Utc),
                        course.Id, course.Code, course.Name, attendance.Status);
                }).ToList(),
                StatusCounts = statusCounts
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<AttendanceSummaryResponse> GetSummaryAsync(
            int studentId,
            int courseOfferingId,
            int userId,
            bool isAdmin,
            CancellationToken ct)
        {
            if (courseOfferingId <= 0)
                throw new InvalidResourceIdException(
                    "Invalid course offering ID.");

            // Students can access only their own summaries.
            if (!isAdmin)
            {
                var currentStudentId =
                    await _repository.GetStudentIdByUserIdAsync(
                        userId, ct);

                if (currentStudentId != studentId)
                {
                    // Teachers must be assigned to the offering.
                    // This check is implemented through an additional
                    // repository method in the next section.
                    var assigned =
                        await _repository.IsAssignedTeacherAsync(
                            userId, courseOfferingId, ct);

                    if (!assigned)
                        throw new UnauthorizedAccessException(
                            "You cannot view this attendance summary.");
                }
            }

            await ValidateEnrollmentAsync(
                studentId, courseOfferingId, ct);

            var records =
                await _repository.GetByStudentAndOfferingAsync(
                    studentId, courseOfferingId, ct);

            var total = await _repository.CountSessionsAsync(
                courseOfferingId, ct);

            var present = records.Count(a => a.Status == "Present");
            var absent = records.Count(a => a.Status == "Absent");
            var late = records.Count(a => a.Status == "Late");

            var percentage = total == 0
                ? 0m
                : Math.Round(
                    (decimal)(present + late) / total * 100,
                    2);

            return new AttendanceSummaryResponse
            {
                StudentId = studentId,
                CourseOfferingId = courseOfferingId,
                TotalSessions = total,
                Present = present,
                Absent = absent,
                Late = late,
                Unmarked = Math.Max(
                    0, total - records.Count),
                AttendancePercentage = percentage
            };
        }
    }
}
