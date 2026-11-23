using SchoolManagementASPBackend.DTOs.StudentProgress;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.AcademicRecords;
using SchoolManagementASPBackend.Services.AcademicRecords;

namespace SchoolManagementASPBackend.Services.StudentProgress;

public class StudentProgressService : IStudentProgressService
{
    private readonly IAcademicRecordRepository _repository;

    public StudentProgressService(
        IAcademicRecordRepository repository)
    {
        _repository = repository;
    }

    public async Task<StudentProgressResponse> GetProgressAsync(
        int studentId,
        CancellationToken cancellationToken)
    {
        if (studentId <= 0)
            throw new ArgumentException("Invalid student ID.");

        var student = await _repository
            .GetStudentWithAcademicRecordsAsync(
                studentId, cancellationToken);

        if (student == null)
            throw new ResourceNotFoundException(
                "Student not found.");

        var finalized =
            AcademicRecordCalculator.GetFinalizedEnrollments(student);

        var latest =
            AcademicRecordCalculator.GetLatestAttempts(finalized);

        var cgpa =
            AcademicRecordCalculator.CalculateGPA(latest);

        var attemptedCredits =
            AcademicRecordCalculator.CalculateAttemptedCredits(latest);

        var earnedCredits =
            AcademicRecordCalculator.CalculateEarnedCredits(latest);

        var requiredCredits = student.Programme.RequiredCreditUnits > 0
            ? student.Programme.RequiredCreditUnits
            : (int?)null;

        int? remainingCredits = requiredCredits.HasValue
            ? Math.Max(0, requiredCredits.Value - earnedCredits)
            : null;

        decimal? completionPercentage = requiredCredits.HasValue
            ? Math.Min(
                100m,
                Math.Round(
                    earnedCredits * 100m / requiredCredits.Value,
                    2))
            : null;

        var completedCourses = latest.Count(
            e => e.Result!.GradePoint > 0);

        var failedCourses = latest
            .Where(e => e.Result!.GradePoint == 0)
            .ToList();

        var inProgressCourses = student.Enrollments
            .Where(e =>
                e.Status == "Enrolled" &&
                e.Result == null)
            .GroupBy(e => e.CourseOffering.CourseId)
            .Select(g => g
                .OrderByDescending(e =>
                    e.CourseOffering.Semester.StartDate)
                .ThenByDescending(e => e.EnrollmentDate)
                .ThenByDescending(e => e.Id)
                .First())
            .Where(e => !latest.Any(l =>
                l.CourseOffering.CourseId ==
                    e.CourseOffering.CourseId &&
                l.Result!.GradePoint > 0))
            .ToList();

        var outstanding = failedCourses
            .Select(e => new OutstandingCourseResponse
            {
                CourseId = e.CourseOffering.CourseId,
                CourseCode = e.CourseOffering.Course.Code,
                CourseName = e.CourseOffering.Course.Name,
                Status = "Failed"
            })
            .Concat(inProgressCourses.Select(e =>
                new OutstandingCourseResponse
                {
                    CourseId = e.CourseOffering.CourseId,
                    CourseCode = e.CourseOffering.Course.Code,
                    CourseName = e.CourseOffering.Course.Name,
                    Status = "In Progress"
                }))
            .GroupBy(c => c.CourseId)
            .Select(g => g.First())
            .OrderBy(c => c.CourseCode)
            .ToList();

        var standing =
            AcademicRecordCalculator.DetermineAcademicStanding(
                cgpa,
                latest.Count > 0);

        bool? eligibleForGraduation = requiredCredits.HasValue
            ? earnedCredits >= requiredCredits.Value &&
              cgpa >= 2.00m &&
              failedCourses.Count == 0 &&
              inProgressCourses.Count == 0
            : null;

        return new StudentProgressResponse
        {
            StudentId = student.Id,
            MatricNumber = student.MatricNumber,
            StudentName =
                $"{student.User.FirstName} {student.User.LastName}",
            ProgrammeName = student.Programme.Name,
            CurrentLevel = student.Level,

            CGPA = cgpa,
            AcademicStanding = standing,

            AttemptedCredits = attemptedCredits,
            EarnedCredits = earnedCredits,
            RequiredCredits = requiredCredits,
            RemainingCredits = remainingCredits,
            CompletionPercentage = completionPercentage,

            CompletedCourses = completedCourses,
            FailedCourses = failedCourses.Count,
            InProgressCourses = inProgressCourses.Count,
            OutstandingCourses = outstanding,
            EligibleForGraduation = eligibleForGraduation
        };
    }
}
