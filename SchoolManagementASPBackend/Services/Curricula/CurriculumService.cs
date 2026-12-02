using SchoolManagementASPBackend.DTOs.Curricula;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.Curricula;

namespace SchoolManagementASPBackend.Services.Curricula;

public sealed class CurriculumService(CurriculumRepository repository)
{
    public async Task<CurriculumResponse> GetProgrammeCurriculumAsync(
        int programmeId, int? level, int? studyYear, int? semesterPosition, CancellationToken cancellationToken)
    {
        ValidateId(programmeId, "Programme");
        var programme = await repository.FindProgrammeAsync(programmeId, cancellationToken)
            ?? throw new ResourceNotFoundException($"Programme with ID {programmeId} was not found.");
        CurriculumSlotRules.ValidateFilter(programme, level, studyYear);
        var slots = await repository.GetValidSlotsAsync(programme, cancellationToken);
        if (slots.Length > 0 && (level.HasValue || studyYear.HasValue || semesterPosition.HasValue) &&
            !slots.Any(slot => (!level.HasValue || slot.Level == level) && (!studyYear.HasValue || slot.StudyYear == studyYear) &&
                (!semesterPosition.HasValue || slot.SemesterPosition == semesterPosition)))
            throw new InvalidResourceException("The filters do not match a valid curriculum slot.");

        var courses = await repository.ReadProgrammePlacementsAsync(programmeId, level, studyYear, semesterPosition, cancellationToken);
        return new CurriculumResponse(slots.Length > 0,
            slots.Where(slot => slot.Level.HasValue).Select(slot => slot.Level!.Value).Distinct().ToArray(),
            slots.Where(slot => slot.StudyYear.HasValue).Select(slot => slot.StudyYear!.Value).Distinct().ToArray(),
            slots.Select(slot => slot.SemesterPosition).Distinct().Order().ToArray(), slots,
            courses, new CurriculumTotals(courses.Count, courses.Sum(course => course.CreditUnits)));
    }

    public Task<CurriculumPlacementResponse> SavePlacementAsync(
        int programmeId, int? assignmentId, CurriculumPlacementRequest request, CancellationToken cancellationToken)
    {
        ValidateId(programmeId, "Programme");
        if (assignmentId.HasValue)
            ValidateId(assignmentId.Value, "Assignment");
        return repository.SavePlacementAsync(programmeId, assignmentId, request, cancellationToken);
    }

    public Task<IReadOnlyList<CurriculumPlacementResponse>> SaveBulkPlacementsAsync(
        int programmeId, CurriculumBulkPlacementRequest request, CancellationToken cancellationToken)
    {
        ValidateId(programmeId, "Programme");
        if (request.Courses.Any(course => course is null))
            throw new InvalidResourceException("Each course must include a course ID and classification.");

        var courses = request.Courses.Select(course => course!).ToArray();
        var repeated = courses.GroupBy(course => course.CourseId).Where(group => group.Count() > 1)
            .Select(group => group.Key).Order().ToArray();
        if (repeated.Length > 0)
            throw new InvalidResourceException($"Course IDs are repeated in the request: {string.Join(", ", repeated)}.");

        return repository.SavePlacementsAsync(programmeId, null,
            new CurriculumSlot(request.Level, request.StudyYear, request.SemesterPosition), courses, cancellationToken);
    }

    public async Task<CurriculumResponse> ReplaceStudyPlanAsync(
        int programmeId, CurriculumPlanRequest request, CancellationToken cancellationToken)
    {
        ValidateId(programmeId, "Programme");
        if (request.Slots!.Any(slot => slot is null))
            throw new InvalidResourceException("Each study plan slot must include a study year and semester position.");
        var slots = request.Slots.Select(slot => (slot!.StudyYear, slot.SemesterPosition)).ToHashSet();
        if (slots.Count != request.Slots.Count)
            throw new InvalidResourceException("The plan contains a repeated study year and semester position.");
        if (slots.Count > 0 && !slots.Any(slot => slot.StudyYear == 1))
            throw new InvalidResourceException("A configured study plan must start at Year 1.");

        await repository.ReplaceStudyPlanAsync(programmeId, slots, cancellationToken);
        return await GetProgrammeCurriculumAsync(programmeId, null, null, null, cancellationToken);
    }

    public async Task<CourseCurriculumPlacementsResponse> GetCoursePlacementsAsync(
        int courseId, CancellationToken cancellationToken)
    {
        ValidateId(courseId, "Course");
        if (!await repository.CourseExistsAsync(courseId, cancellationToken))
            throw new ResourceNotFoundException($"Course with ID {courseId} was not found.");

        return new CourseCurriculumPlacementsResponse(courseId,
            await repository.ReadCoursePlacementsAsync(courseId, cancellationToken));
    }

    public Task DeletePlacementAsync(int programmeId, int assignmentId, CancellationToken cancellationToken)
    {
        ValidateId(programmeId, "Programme");
        ValidateId(assignmentId, "Assignment");
        return repository.DeletePlacementAsync(programmeId, assignmentId, cancellationToken);
    }

    private static void ValidateId(int id, string resource)
    {
        if (id <= 0)
            throw new InvalidResourceIdException($"{resource} ID must be greater than zero.");
    }
}
