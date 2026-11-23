
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.DTOs.Results;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Results;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Results
{
    public class ResultService : IResultService
    {
        private readonly IResultRepository _repository;

        public ResultService(IResultRepository repository)
        {
            _repository = repository;
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
                throw new InvalidResourceIdException(
                    "The supplied ID must be greater than zero.");
        }

        private static void EnsureEligible(Enrollment enrollment)
        {
            if (enrollment.Status != EnrollmentStatuses.Enrolled &&
                enrollment.Status != EnrollmentStatuses.Completed)
            {
                throw new ArgumentException(
                    "Results cannot be recorded for a dropped enrollment.");
            }
        }

        private async Task EnsureAssignedTeacherAsync(
            int courseOfferingId, int userId, CancellationToken ct)
        {
            if (!await _repository.IsAssignedTeacherAsync(
                    courseOfferingId, userId, ct))
            {
                throw new UnauthorizedAccessException(
                    "You are not assigned to this course offering.");
            }
        }

        private static ResultResponse Map(Result result)
        {
            var enrollment = result.Enrollment;
            var offering = enrollment.CourseOffering;

            return new ResultResponse
            {
                Id = result.Id,
                EnrollmentId = result.EnrollmentId,
                StudentId = enrollment.StudentId,
                MatricNumber = enrollment.Student.MatricNumber,
                CourseOfferingId = offering.Id,
                CourseCode = offering.Course.Code,
                CourseName = offering.Course.Name,
                CreditUnits = offering.Course.CreditUnits,
                SemesterId = offering.SemesterId,
                SemesterName = offering.Semester.Name,
                Score = result.Score,
                Grade = result.Grade,
                GradePoint = result.GradePoint,
                Status = result.Status,
                SubmittedAtUtc = result.SubmittedAtUtc,
                ReviewedAtUtc = result.ReviewedAtUtc,
                PublishedAtUtc = result.PublishedAtUtc,
                RejectionReason = result.RejectionReason
            };
        }

        private static ResultAudit Audit(
            Result result,
            int actorUserId,
            string action,
            string? previousStatus,
            decimal? previousScore = null,
            string? reason = null)
        {
            return new ResultAudit
            {
                Result = result,
                ActorUserId = actorUserId,
                Action = action,
                PreviousStatus = previousStatus,
                NewStatus = result.Status,
                PreviousScore = previousScore,
                NewScore = result.Score,
                Reason = reason,
                CreatedAtUtc = DateTime.UtcNow
            };
        }

        public async Task<ResultResponse> RecordAsync(
            RecordResultRequest request,
            int userId,
            CancellationToken ct)
        {
            ValidateId(request.EnrollmentId);

            var enrollment = await _repository.GetEnrollmentAsync(
                request.EnrollmentId, ct);

            if (enrollment is null)
                throw new ResourceNotFoundException(
                    "Enrollment was not found.");

            await EnsureAssignedTeacherAsync(
                enrollment.CourseOfferingId, userId, ct);

            EnsureEligible(enrollment);

            var existing = await _repository.GetByEnrollmentIdAsync(
                request.EnrollmentId, ct);

            if (existing is not null)
                throw new DuplicateResourceException(
                    "A result already exists for this enrollment.");

            var (grade, gradePoint) =
                GradeCalculator.Calculate(request.Score);

            var result = new Result
            {
                EnrollmentId = request.EnrollmentId,
                Score = request.Score,
                Grade = grade,
                GradePoint = gradePoint,
                Status = ResultStatuses.Draft
            };

            await _repository.AddAsync(result, ct);

            await _repository.AddAuditAsync(
                Audit(result, userId, "Created", null), ct);

            await _repository.SaveChangesAsync(ct);

            // Reload with all required navigation properties.
            var saved = await _repository.GetByIdAsync(result.Id, ct);

            return Map(saved!);
        }

        public async Task<ResultResponse> UpdateAsync(
            int id,
            UpdateResultRequest request,
            int userId,
            CancellationToken ct)
        {
            ValidateId(id);

            var result = await _repository.GetByIdAsync(id, ct);

            if (result is null)
                throw new ResourceNotFoundException(
                    "Result was not found.");

            await EnsureAssignedTeacherAsync(
                result.Enrollment.CourseOfferingId,
                userId, ct);

            if (result.Status != ResultStatuses.Draft &&
                result.Status != ResultStatuses.Rejected)
            {
                throw new InvalidOperationException(
                    "Only draft or rejected results can be edited.");
            }

            EnsureEligible(result.Enrollment);

            var previousScore = result.Score;
            var previousStatus = result.Status;

            var (grade, gradePoint) =
                GradeCalculator.Calculate(request.Score);

            result.Score = request.Score;
            result.Grade = grade;
            result.GradePoint = gradePoint;
            result.Status = ResultStatuses.Draft;
            result.RejectionReason = null;
            result.SubmittedAtUtc = null;
            result.ReviewedAtUtc = null;
            result.ReviewedByUserId = null;

            await _repository.AddAuditAsync(
                Audit(result, userId, "Updated",
                    previousStatus, previousScore), ct);

            await _repository.SaveChangesAsync(ct);

            return Map(result);
        }

        public async Task<ResultResponse> SubmitAsync(
            int id, int userId, CancellationToken ct)
        {
            ValidateId(id);

            var result = await _repository.GetByIdAsync(id, ct);

            if (result is null)
                throw new ResourceNotFoundException(
                    "Result was not found.");

            await EnsureAssignedTeacherAsync(
                result.Enrollment.CourseOfferingId,
                userId, ct);

            if (result.Status != ResultStatuses.Draft)
                throw new InvalidOperationException(
                    "Only draft results can be submitted.");

            EnsureEligible(result.Enrollment);

            var previousStatus = result.Status;

            result.Status = ResultStatuses.Submitted;
            result.SubmittedAtUtc = DateTime.UtcNow;

            await _repository.AddAuditAsync(
                Audit(result, userId, "Submitted", previousStatus), ct);

            await _repository.SaveChangesAsync(ct);

            return Map(result);
        }

        public async Task<ResultResponse> PublishAsync(
            int id, int adminUserId, CancellationToken ct)
        {
            ValidateId(id);

            var result = await _repository.GetByIdAsync(id, ct);

            if (result is null)
                throw new ResourceNotFoundException(
                    "Result was not found.");

            if (result.Status != ResultStatuses.Submitted)
                throw new InvalidOperationException(
                    "Only submitted results can be published.");

            EnsureEligible(result.Enrollment);

            var previousStatus = result.Status;
            var now = DateTime.UtcNow;

            result.Status = ResultStatuses.Published;
            result.ReviewedByUserId = adminUserId;
            result.ReviewedAtUtc = now;
            result.PublishedAtUtc = now;
            result.RejectionReason = null;

            await _repository.AddAuditAsync(
                Audit(result, adminUserId, "Published",
                    previousStatus), ct);

            await _repository.SaveChangesAsync(ct);

            return Map(result);
        }

        public async Task<ResultResponse> RejectAsync(
            int id,
            RejectResultRequest request,
            int adminUserId,
            CancellationToken ct)
        {
            ValidateId(id);

            var result = await _repository.GetByIdAsync(id, ct);

            if (result is null)
                throw new ResourceNotFoundException(
                    "Result was not found.");

            if (result.Status != ResultStatuses.Submitted)
                throw new InvalidOperationException(
                    "Only submitted results can be rejected.");

            var reason = request.Reason?.Trim();

            if (string.IsNullOrWhiteSpace(reason) ||
                reason.Length < 5 || reason.Length > 500)
                throw new ArgumentException(
                    "A rejection reason of 5 to 500 characters is required.");

            var previousStatus = result.Status;

            result.Status = ResultStatuses.Rejected;
            result.RejectionReason = reason;
            result.ReviewedByUserId = adminUserId;
            result.ReviewedAtUtc = DateTime.UtcNow;

            await _repository.AddAuditAsync(
                Audit(result, adminUserId, "Rejected",
                    previousStatus, reason: reason), ct);

            await _repository.SaveChangesAsync(ct);

            return Map(result);
        }

        public async Task<ResultPaginationResponse>
            GetTeacherResultsAsync(PageQuery pageQuery, int userId, CancellationToken ct)
        {
            var (items, count) = await _repository.GetTeacherResultsAsync(pageQuery, userId, ct);

            var response = new ResultPaginationResponse
            {
                Results = items.Select(Map).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<ResultPaginationResponse>
            GetSubmittedResultsAsync(PageQuery pageQuery, CancellationToken ct)
        {
            var (items, count) = await _repository.GetSubmittedResultsAsync(pageQuery, ct);

            var response = new ResultPaginationResponse
            {
                Results = items.Select(Map).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        private async Task<int> GetStudentIdAsync(
            int userId, CancellationToken ct)
        {
            var studentId = await _repository.GetStudentIdByUserIdAsync(
                userId, ct);

            if (studentId is null)
                throw new ResourceNotFoundException(
                    "Student profile was not found.");

            return studentId.Value;
        }

        public async Task<ResultPaginationResponse>
            GetMyResultsAsync(PageQuery pageQuery, int userId, CancellationToken ct)
        {
            var studentId = await GetStudentIdAsync(userId, ct);

            var (items, count) = await _repository.GetStudentPublishedResultsPageAsync(pageQuery, studentId, ct);

            var response = new ResultPaginationResponse
            {
                Results = items.Select(Map).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<SemesterGpaResponse> GetSemesterGpaAsync(
            PageQuery pageQuery,
            int userId, int semesterId, CancellationToken ct)
        {
            ValidateId(semesterId);

            var studentId = await GetStudentIdAsync(userId, ct);

            var semesterEnrollments =
                await _repository.GetStudentEnrollmentsAsync(studentId, ct, semesterId);

            var eligibleEnrollments = semesterEnrollments
                .Where(e => e.Status != EnrollmentStatuses.Dropped)
                .ToList();

            if (eligibleEnrollments.Count == 0)
                throw new ResourceNotFoundException(
                    "No eligible enrollments found for this semester.");

            var (publishedCount, totalUnits, weightedPoints) =
                await _repository.GetPublishedSemesterTotalsAsync(studentId, semesterId, ct);

            var gpa = totalUnits == 0
                ? 0m
                : Math.Round(
                    (decimal)weightedPoints / totalUnits,
                    2, MidpointRounding.AwayFromZero);

            var (items, count) = await _repository.GetStudentPublishedResultsPageAsync(
                pageQuery, studentId, ct, semesterId);
            var response = new SemesterGpaResponse
            {
                SemesterId = semesterId,
                SemesterName =
                    eligibleEnrollments[0].CourseOffering.Semester.Name,
                TotalCreditUnits = totalUnits,
                Gpa = gpa,
                IsComplete = publishedCount == eligibleEnrollments.Count,
                Results = items.Select(Map).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<CgpaResponse> GetCgpaAsync(
            int userId, CancellationToken ct)
        {
            var studentId = await GetStudentIdAsync(userId, ct);

            var enrollments =
                await _repository.GetStudentEnrollmentsAsync(studentId, ct);

            var eligibleCount = enrollments.Count(e =>
                e.Status != EnrollmentStatuses.Dropped);

            var results =
                await _repository.GetStudentPublishedResultsAsync(
                    studentId, ct);

            var totalUnits = results.Sum(
                r => r.Enrollment.CourseOffering.Course.CreditUnits);

            var weightedPoints = results.Sum(
                r => r.GradePoint *
                     r.Enrollment.CourseOffering.Course.CreditUnits);

            var cgpa = totalUnits == 0
                ? 0m
                : Math.Round(
                    (decimal)weightedPoints / totalUnits,
                    2, MidpointRounding.AwayFromZero);

            return new CgpaResponse
            {
                StudentId = studentId,
                TotalCreditUnits = totalUnits,
                Cgpa = cgpa,
                PublishedResultCount = results.Count,
                IsComplete = eligibleCount == results.Count
            };
        }
    }
}
