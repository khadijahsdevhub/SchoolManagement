using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.DTOs.Curricula;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.CourseOfferings;
using SchoolManagementASPBackend.Repositories.Curricula;
using SchoolManagementASPBackend.Services.Curricula;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Services.CourseOfferings;

public sealed class CurriculumOfferingService(
    SchoolDbContext context, CurriculumRepository curricula, CourseOfferingRepository offerings)
{
    public async Task<CurriculumOfferingSlotResponse> GetSlotAsync(
        CurriculumOfferingSlotRequest request, CancellationToken cancellationToken)
    {
        var (academicSessionId, configured, placements) = await ResolveSlotAsync(request, cancellationToken);
        var existing = await offerings.ReadSemesterOfferingsAsync(
            request.SemesterId, placements.Select(row => row.CourseId).ToArray(), cancellationToken);
        var rows = placements.Select(row =>
        {
            existing.TryGetValue(row.CourseId, out var offering);
            return new CurriculumOfferingCourse(row.CourseId, row.Code, row.Name, row.CreditUnits,
                row.DepartmentId, row.DepartmentName, row.Classification, offering?.Id, offering?.TeacherId, offering?.TeacherName);
        }).ToArray();

        return new CurriculumOfferingSlotResponse(request.ProgrammeId, request.SemesterId, academicSessionId,
            request.SemesterPosition, request.Level, request.StudyYear, configured, rows);
    }

    public async Task<IReadOnlyList<CourseOfferingResponse>> CreateBulkAsync(
        BulkCourseOfferingRequest request, CancellationToken cancellationToken)
    {
        var courses = request.Courses?.OfType<BulkCourseOfferingItem>().ToArray() ?? [];
        var courseIds = courses.Select(row => row.CourseId).Distinct().Order().ToArray();
        if (courses.Length == 0 || courses.Length != request.Courses!.Count)
            throw new BulkCourseOfferingException(400, "Provide at least one course and teacher pair, with no null rows.", courseIds);

        var malformed = courses.Where(row => row.CourseId <= 0 || row.TeacherId <= 0)
            .Select(row => row.CourseId).Distinct().Order().ToArray();
        if (malformed.Length > 0)
            throw new BulkCourseOfferingException(400, "Course and teacher IDs must be positive.", malformed);

        var repeated = courses.GroupBy(row => row.CourseId).Where(group => group.Count() > 1)
            .Select(group => group.Key).Order().ToArray();
        if (repeated.Length > 0)
            throw new BulkCourseOfferingException(400, "A course may appear only once in the batch.", repeated);

        List<CurriculumPlacementResponse> placements;
        try
        {
            var (_, configured, rows) = await ResolveSlotAsync(request, cancellationToken);
            if (!configured)
                throw new InvalidResourceException("This programme has no configured curriculum slots.");
            placements = rows;
        }
        catch (InvalidResourceException exception)
        {
            throw new BulkCourseOfferingException(400, exception.Message, courseIds);
        }
        catch (ResourceNotFoundException exception)
        {
            throw new BulkCourseOfferingException(404, exception.Message, courseIds);
        }

        var departments = placements.ToDictionary(row => row.CourseId, row => row.DepartmentId);
        var outsideSlot = courseIds.Where(id => !departments.ContainsKey(id)).ToArray();
        if (outsideSlot.Length > 0)
            throw new BulkCourseOfferingException(400, "These courses are outside the resolved curriculum slot.", outsideSlot);

        var existing = await offerings.ReadSemesterOfferingsAsync(request.SemesterId, courseIds, cancellationToken);
        if (existing.Count > 0)
            throw new BulkCourseOfferingException(409, "These courses are already offered in the selected semester.",
                existing.Keys.Order().ToArray());

        var teacherIds = courses.Select(row => row.TeacherId).Distinct().ToArray();
        var activeTeachers = await context.Teachers.AsNoTracking()
            .Where(teacher => teacherIds.Contains(teacher.Id) && teacher.User.IsActive)
            .ToDictionaryAsync(teacher => teacher.Id, teacher => teacher.DepartmentId, cancellationToken);
        var ineligible = courses.Where(row =>
                !activeTeachers.TryGetValue(row.TeacherId, out var departmentId) || departmentId != departments[row.CourseId])
            .Select(row => row.CourseId).Order().ToArray();
        if (ineligible.Length > 0)
            throw new BulkCourseOfferingException(400,
                "Choose an active instructor from each course's owning department.", ineligible);

        var entities = courses.Select(row => new CourseOffering
        {
            CourseId = row.CourseId,
            TeacherId = row.TeacherId,
            SemesterId = request.SemesterId
        }).ToArray();
        return await offerings.CreateBulkAsync(request.SemesterId, entities, cancellationToken);
    }

    private async Task<(int AcademicSessionId, bool Configured, List<CurriculumPlacementResponse> Placements)> ResolveSlotAsync(
        CurriculumOfferingSlotRequest request, CancellationToken cancellationToken)
    {
        if (request.ProgrammeId <= 0 || request.SemesterId <= 0)
            throw new InvalidResourceException("Programme and semester IDs must be positive.");
        if (request.SemesterPosition is not (1 or 2))
            throw new InvalidResourceException("Specify semesterPosition as 1 or 2 for the selected scheduled semester.");

        var programme = await curricula.FindProgrammeAsync(request.ProgrammeId, cancellationToken)
            ?? throw new ResourceNotFoundException($"Programme with ID {request.ProgrammeId} was not found.");
        var semester = await context.Semesters.AsNoTracking()
            .Where(semester => semester.Id == request.SemesterId)
            .Select(semester => new { semester.AcademicSessionId, semester.SemesterPosition })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ResourceNotFoundException($"Semester with ID {request.SemesterId} was not found.");

        if (semester.SemesterPosition is null)
            throw new InvalidResourceException(
                $"Semester {request.SemesterId} has no curriculum semester position. Assign position 1 or 2 before scheduling curriculum offerings.");
        if (semester.SemesterPosition != request.SemesterPosition)
            throw new InvalidResourceException(
                $"Semester {request.SemesterId} has semesterPosition {semester.SemesterPosition}. The request supplied {request.SemesterPosition}.");

        CurriculumSlotRules.ValidateFilter(programme, request.Level, request.StudyYear);
        if (CurriculumSlotRules.IsUndergraduate(programme) ? request.Level is null or <= 0 : request.StudyYear is null or <= 0)
            throw new InvalidResourceException(CurriculumSlotRules.IsUndergraduate(programme)
                ? "Specify a positive level for an undergraduate curriculum."
                : "Specify a positive studyYear for a postgraduate or doctorate curriculum.");

        var slots = await curricula.GetValidSlotsAsync(programme, cancellationToken);
        if (slots.Length == 0)
            return (semester.AcademicSessionId, false, []);

        if (!slots.Contains(new CurriculumSlot(request.Level, request.StudyYear, request.SemesterPosition)))
            throw new InvalidResourceException("The selected level or study year and semester position do not form a valid curriculum slot.");

        var rows = await curricula.ReadProgrammePlacementsAsync(
            request.ProgrammeId, request.Level, request.StudyYear, request.SemesterPosition, cancellationToken);
        return (semester.AcademicSessionId, true, rows);
    }
}
