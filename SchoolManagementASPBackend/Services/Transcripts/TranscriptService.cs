using SchoolManagementASPBackend.DTOs.Transcripts;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.AcademicRecords;
using SchoolManagementASPBackend.Services.AcademicRecords;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Transcripts;

public class TranscriptService : ITranscriptService
{
    private readonly IAcademicRecordRepository _repository;

    public TranscriptService(
        IAcademicRecordRepository repository)
    {
        _repository = repository;
    }

    private static readonly PageSorting<TranscriptSemesterResponse> SemesterSorting = new(
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["semesterName"] = x => x.SemesterName,
            ["academicSessionName"] = x => x.AcademicSessionName,
            ["attemptedCredits"] = x => x.AttemptedCredits,
            ["earnedCredits"] = x => x.EarnedCredits,
            ["gpa"] = x => x.GPA,
        },
        x => x.SemesterId);

    private static readonly PageSorting<TranscriptCourseResponse> CourseSorting = new(
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["courseCode"] = x => x.CourseCode,
            ["courseName"] = x => x.CourseName,
            ["creditUnits"] = x => x.CreditUnits,
            ["score"] = x => x.Score,
            ["grade"] = x => x.Grade,
            ["gradePoint"] = x => x.GradePoint,
            ["qualityPoints"] = x => x.QualityPoints,
            ["countsTowardCGPA"] = x => x.CountsTowardCGPA,
        },
        x => x.EnrollmentId);

    public async Task<TranscriptResponse> GetTranscriptAsync(
        PageQuery pageQuery,
        int studentId,
        CancellationToken cancellationToken)
    {
        var response = await BuildTranscriptAsync(studentId, cancellationToken);
        var (items, count) = SemesterSorting.Read(
            response.Semesters, pageQuery, defaultKey: x => x.SemesterStartDate);
        response.Semesters = items;
        response.SetPage(pageQuery, count);
        return response;
    }

    private async Task<TranscriptResponse> BuildTranscriptAsync(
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
            .Select(g =>
            {
                var semester = g.First().CourseOffering.Semester;
                var records = g.ToList();

                return new TranscriptSemesterResponse
                {
                    SemesterId = semester.Id,
                    SemesterStartDate = semester.StartDate,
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
                        .ThenBy(e => e.Id)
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

    public async Task<TranscriptSemesterPageResponse>
        GetSemesterTranscriptAsync(
            PageQuery pageQuery,
            int studentId,
            int semesterId,
            CancellationToken cancellationToken)
    {
        if (semesterId <= 0)
            throw new ArgumentException("Invalid semester ID.");

        var transcript = await BuildTranscriptAsync(
            studentId, cancellationToken);

        var semester = transcript.Semesters.FirstOrDefault(
            s => s.SemesterId == semesterId)
            ?? throw new ResourceNotFoundException(
                "No finalized academic records found for this semester.");
        var (items, count) = CourseSorting.Read(semester.Courses, pageQuery, "courseCode");
        var response = new TranscriptSemesterPageResponse
        {
            SemesterId = semester.SemesterId,
            SemesterName = semester.SemesterName,
            AcademicSessionName = semester.AcademicSessionName,
            AttemptedCredits = semester.AttemptedCredits,
            EarnedCredits = semester.EarnedCredits,
            GPA = semester.GPA,
            Courses = items
        };
        response.SetPage(pageQuery, count);
        return response;
    }

    private static TranscriptCourseResponse MapCourse(
        Enrollment enrollment,
        bool countsTowardCGPA)
    {
        var course = enrollment.CourseOffering.Course;
        var result = enrollment.Result!;

        return new TranscriptCourseResponse
        {
            EnrollmentId = enrollment.Id,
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
