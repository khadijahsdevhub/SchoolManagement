
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Enrollments;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Students;

namespace SchoolManagementASPBackend.Services.Enrollments
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly IEnrollmentRepository _repository;

        public EnrollmentService(IEnrollmentRepository repository)
        {
            _repository = repository;
        }

        public async Task<StudentEnrollmentsPage> GetStudentEnrollmentsAsync(
            int studentId, PageQuery pageQuery, int? academicSessionId, int? semesterId,
            CancellationToken cancellationToken)
        {
            ValidateId(studentId);
            if (!await _repository.StudentExistsAsync(studentId, cancellationToken))
                throw new ResourceNotFoundException("Student not found.");

            var (items, count) = await _repository.GetStudentEnrollmentsAsync(
                studentId, pageQuery, academicSessionId, semesterId, cancellationToken);
            var response = new StudentEnrollmentsPage
            {
                Enrollments = items.Select(enrollment =>
                {
                    var offering = enrollment.CourseOffering;
                    var semester = offering.Semester;
                    return new StudentEnrollmentItem(
                        enrollment.Id, enrollment.StudentId, offering.CourseId,
                        offering.Course.Code, offering.Course.Name, offering.Id,
                        semester.AcademicSessionId, semester.AcademicSession.Name,
                        semester.Id, semester.Name, enrollment.EnrollmentDate, enrollment.Status);
                }).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<EnrollmentResponse> EnrollAsync(
            int userId,
            CreateEnrollmentRequest request,
            CancellationToken cancellationToken)
        {
            ValidateId(request.CourseOfferingId);

            var student = await GetStudentAsync(
                userId, cancellationToken);

            var offering = await _repository.GetCourseOfferingByIdAsync(
                request.CourseOfferingId, cancellationToken);

            if (offering is null)
            {
                throw new ResourceNotFoundException(
                    "Course offering was not found.");
            }

            if (student.Programme.DepartmentId !=
                offering.Course.DepartmentId)
            {
                throw new ArgumentException(
                    "Students can only enroll in courses belonging to their department.");
            }

            ValidateEnrollmentWindow(offering.Semester);

            var existing =
                await _repository.GetByStudentAndOfferingAsync(
                    student.Id,
                    offering.Id,
                    cancellationToken);

            if (existing is not null)
            {
                if (existing.Status == EnrollmentStatuses.Enrolled)
                {
                    throw new DuplicateResourceException(
                        "You are already enrolled in this course offering.");
                }

                if (existing.Status == EnrollmentStatuses.Completed)
                {
                    throw new DuplicateResourceException(
                        "This enrollment has already been completed.");
                }

                if (existing.Result is not null)
                {
                    throw new DuplicateResourceException(
                        "An enrollment with a recorded result cannot be reactivated.");
                }

                if (existing.Status != EnrollmentStatuses.Dropped)
                {
                    throw new ArgumentException(
                        "The existing enrollment has an unsupported status.");
                }

                existing.Status = EnrollmentStatuses.Enrolled;

                // Preserve the original EnrollmentDate.
                return MapToResponse(
                    await _repository.UpdateAsync(
                        existing, cancellationToken));
            }

            var enrollment = new Enrollment
            {
                StudentId = student.Id,
                CourseOfferingId = offering.Id,
                EnrollmentDate = DateTime.UtcNow,
                Status = EnrollmentStatuses.Enrolled
            };

            try
            {
                var created = await _repository.CreateAsync(
                    enrollment, cancellationToken);

                return MapToResponse(created);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sqlException &&
                (sqlException.Number == 2601 ||
                 sqlException.Number == 2627))
            {
                throw new DuplicateResourceException(
                    "An enrollment already exists for this course offering.");
            }
        }

        public async Task<EnrollmentResponse> DropAsync(
            int userId,
            int enrollmentId,
            CancellationToken cancellationToken)
        {
            ValidateId(enrollmentId);

            var student = await GetStudentAsync(
                userId, cancellationToken);

            var enrollment = await _repository.GetByIdAsync(
                enrollmentId, cancellationToken);

            if (enrollment is null ||
                enrollment.StudentId != student.Id)
            {
                throw new ResourceNotFoundException(
                    "Enrollment was not found.");
            }

            ValidateEnrollmentWindow(
                enrollment.CourseOffering.Semester);

            if (enrollment.Status != EnrollmentStatuses.Enrolled)
            {
                throw new ArgumentException(
                    "Only active enrollments can be dropped.");
            }

            if (enrollment.Result is not null)
            {
                throw new ArgumentException(
                    "An enrollment with a recorded result cannot be dropped.");
            }

            enrollment.Status = EnrollmentStatuses.Dropped;

            var updated = await _repository.UpdateAsync(
                enrollment, cancellationToken);

            return MapToResponse(updated);
        }

        public async Task<EnrollmentResponse> GetMineByIdAsync(
            int userId,
            int enrollmentId,
            CancellationToken cancellationToken)
        {
            ValidateId(enrollmentId);

            var student = await GetStudentAsync(
                userId, cancellationToken);

            var enrollment = await _repository.GetByIdAsync(
                enrollmentId, cancellationToken);

            if (enrollment is null ||
                enrollment.StudentId != student.Id)
            {
                throw new ResourceNotFoundException(
                    "Enrollment was not found.");
            }

            return MapToResponse(enrollment);
        }

        public async Task<EnrollmentPaginationResponse> GetMineAsync(
            PageQuery pageQuery,
            int userId,
            CancellationToken cancellationToken)
        {
            var student = await GetStudentAsync(
                userId, cancellationToken);

            var (items, count) = await _repository.GetByStudentIdAsync(pageQuery, student.Id, cancellationToken);

            var response = new EnrollmentPaginationResponse
            {
                Enrollments = items.Select(enrollment => MapToResponse(enrollment)).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<EnrollmentResponse> GetByIdAsync(
            int enrollmentId,
            CancellationToken cancellationToken)
        {
            ValidateId(enrollmentId);

            var enrollment = await _repository.GetByIdAsync(
                enrollmentId, cancellationToken);

            if (enrollment is null)
            {
                throw new ResourceNotFoundException(
                    "Enrollment was not found.");
            }

            return MapToResponse(enrollment);
        }

        public async Task<EnrollmentPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            CancellationToken cancellationToken, int? courseOfferingId = null, int? semesterId = null,
            string? status = null, string? searchTerm = null)
        {
            if (status is not null)
            {
                var value = status.Trim();
                string[] allowedStatuses = [EnrollmentStatuses.Enrolled, EnrollmentStatuses.Dropped, EnrollmentStatuses.Completed];
                status = allowedStatuses.FirstOrDefault(allowed => allowed.Equals(value, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ArgumentException("Status must be Enrolled, Dropped, or Completed.");
            }

            searchTerm = searchTerm?.Trim();
            if (searchTerm?.Length > 100)
                throw new ArgumentException("SearchTerm must be at most 100 characters.");

            var (items, count) = await _repository.GetAllAsync(
                pageQuery, cancellationToken, courseOfferingId, semesterId, status, searchTerm);

            var response = new EnrollmentPaginationResponse
            {
                Enrollments = items.Select(enrollment => MapToResponse(enrollment, includeStudentName: true)).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<EnrollmentOverviewResponse> GetOverviewAsync(int semesterId, CancellationToken cancellationToken)
        {
            ValidateId(semesterId);
            var breakdown = await _repository.GetSemesterBreakdownAsync(semesterId, cancellationToken)
                ?? throw new ResourceNotFoundException($"Semester with ID {semesterId} was not found.");

            var totals = new EnrollmentCounts(
                breakdown.Sum(row => row.TotalCount),
                breakdown.Sum(row => row.EnrolledCount),
                breakdown.Sum(row => row.DroppedCount),
                breakdown.Sum(row => row.CompletedCount));
            return new EnrollmentOverviewResponse(new EnrollmentOverviewScope(semesterId), totals, breakdown);
        }

        private async Task<Student> GetStudentAsync(
            int userId,
            CancellationToken cancellationToken)
        {
            if (userId <= 0)
            {
                throw new UnauthorizedAccessException(
                    "Invalid authenticated user.");
            }

            var student = await _repository.GetStudentByUserIdAsync(
                userId, cancellationToken);

            if (student is null)
            {
                throw new ResourceNotFoundException(
                    "Student profile was not found.");
            }

            return student;
        }

        private static void ValidateEnrollmentWindow(Semester semester)
        {
            var now = DateTime.UtcNow;

            // Database datetime2 values are stored using UTC convention.
            if (now < semester.EnrollmentStartDate ||
                now >= semester.EnrollmentEndDate)
            {
                throw new ArgumentException(
                    "Enrollment is not currently open for this semester.");
            }
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "ID must be greater than zero.");
            }
        }

        private static EnrollmentResponse MapToResponse(
            Enrollment enrollment, bool includeStudentName = false)
        {
            var offering = enrollment.CourseOffering;

            return new EnrollmentResponse
            {
                Id = enrollment.Id,
                StudentId = enrollment.StudentId,
                MatricNumber = enrollment.Student.MatricNumber,
                StudentName = includeStudentName
                    ? $"{enrollment.Student.User.FirstName} {enrollment.Student.User.LastName}"
                    : null,
                CourseOfferingId = enrollment.CourseOfferingId,
                CourseCode = offering.Course.Code,
                CourseName = offering.Course.Name,
                SemesterId = offering.SemesterId,
                SemesterName = offering.Semester.Name,
                AcademicSessionName =
                    offering.Semester.AcademicSession.Name,
                EnrollmentDate = enrollment.EnrollmentDate,
                Status = enrollment.Status
            };
        }
    }
}
