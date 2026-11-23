using SchoolManagementASPBackend.DTOs.Transcripts;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.AcademicRecords;
using SchoolManagementASPBackend.Services.AcademicRecords;

namespace SchoolManagementASPBackend.Services.Transcripts;

public class TranscriptService : ITranscriptService
{
    private readonly IAcademicRecordRepository _repository;

    public TranscriptService(
        IAcademicRecordRepository repository)
    {
        _repository = repository;
    }

    public async Task<TranscriptResponse> GetTranscriptAsync(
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

        var latestIds = latest
            .Select(e => e.Id)
            .ToHashSet();

        var semesters = finalized
            .GroupBy(e => e.CourseOffering.SemesterId)
            .OrderBy(g => g.First()
                .CourseOffering.Semester.StartDate)
            .ThenBy(g => g.Key)
            .Select(g =>
            {
                var semester = g.First().CourseOffering.Semester;
                var records = g.ToList();

                return new TranscriptSemesterResponse
                {
                    SemesterId = semester.Id,
                    SemesterName = semester.Name,
                    AcademicSessionName =
                        semester.AcademicSession.Name,

                    AttemptedCredits =
                        AcademicRecordCalculator
                            .CalculateAttemptedCredits(records),

                    EarnedCredits =
                        AcademicRecordCalculator
                            .CalculateEarnedCredits(
                                records.Where(e =>
                                    latestIds.Contains(e.Id))),

                    GPA =
                        AcademicRecordCalculator.CalculateGPA(records),

                    Courses = records
                        .OrderBy(e => e.CourseOffering.Course.Code)
                        .Select(e => MapCourse(
                            e, latestIds.Contains(e.Id)))
                        .ToList()
                };
            })
            .ToList();

        return new TranscriptResponse
        {
            StudentId = student.Id,
            MatricNumber = student.MatricNumber,
            StudentName =
                $"{student.User.FirstName} {student.User.LastName}",
            ProgrammeName = student.Programme.Name,
            CurrentLevel = student.Level,

            TotalAttemptedCredits =
                AcademicRecordCalculator
                    .CalculateAttemptedCredits(latest),

            TotalEarnedCredits =
                AcademicRecordCalculator
                    .CalculateEarnedCredits(latest),

            CGPA = AcademicRecordCalculator.CalculateGPA(latest),
            Semesters = semesters
        };
    }

    public async Task<TranscriptSemesterResponse>
        GetSemesterTranscriptAsync(
            int studentId,
            int semesterId,
            CancellationToken cancellationToken)
    {
        if (semesterId <= 0)
            throw new ArgumentException("Invalid semester ID.");

        var transcript = await GetTranscriptAsync(
            studentId, cancellationToken);

        return transcript.Semesters.FirstOrDefault(
            s => s.SemesterId == semesterId)
            ?? throw new ResourceNotFoundException(
                "No finalized academic records found for this semester.");
    }

    private static TranscriptCourseResponse MapCourse(
        Enrollment enrollment,
        bool countsTowardCGPA)
    {
        var course = enrollment.CourseOffering.Course;
        var result = enrollment.Result!;

        return new TranscriptCourseResponse
        {
            CourseId = course.Id,
            CourseCode = course.Code,
            CourseName = course.Name,
            CreditUnits = course.CreditUnits,
            Score = result.Score,
            Grade = result.Grade,
            GradePoint = result.GradePoint,
            QualityPoints = course.CreditUnits * result.GradePoint,
            CountsTowardCGPA = countsTowardCGPA
        };
    }
}
