using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Curricula;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Services.Curricula;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Curricula;

public sealed class CurriculumRepository(SchoolDbContext context)
{
    public Task<Programme?> FindProgrammeAsync(int id, CancellationToken cancellationToken) =>
        context.Programmes.AsNoTracking().SingleOrDefaultAsync(programme => programme.Id == id, cancellationToken);

    public Task<bool> CourseExistsAsync(int id, CancellationToken cancellationToken) =>
        context.Courses.AnyAsync(course => course.Id == id, cancellationToken);

    public async Task<CurriculumSlot[]> GetValidSlotsAsync(Programme programme, CancellationToken cancellationToken)
    {
        if (CurriculumSlotRules.IsUndergraduate(programme))
            return CurriculumSlotRules.UndergraduateSlots(programme.DurationInYears);

        return await context.Curricula.AsNoTracking().Where(curriculum => curriculum.ProgrammeId == programme.Id)
            .SelectMany(curriculum => curriculum.StudySlots)
            .OrderBy(slot => slot.StudyYear).ThenBy(slot => slot.SemesterPosition)
            .Select(slot => new CurriculumSlot(null, slot.StudyYear, slot.SemesterPosition))
            .ToArrayAsync(cancellationToken);
    }

    public Task<List<CourseCurriculumPlacementResponse>> ReadCoursePlacementsAsync(int courseId, CancellationToken cancellationToken) =>
        context.CurriculumCourses.AsNoTracking().Where(placement => placement.CourseId == courseId)
            .OrderBy(placement => placement.Curriculum.Programme.Name).ThenBy(placement => placement.Curriculum.ProgrammeId)
            .Select(placement => new CourseCurriculumPlacementResponse(
                placement.Curriculum.ProgrammeId, placement.Curriculum.Programme.Name,
                placement.Curriculum.Programme.Code, placement.Id, placement.Level, placement.StudyYear,
                placement.SemesterPosition, placement.Classification))
            .ToListAsync(cancellationToken);

    public Task<List<CurriculumPlacementResponse>> ReadProgrammePlacementsAsync(
        int programmeId, int? level, int? studyYear, int? semesterPosition, CancellationToken cancellationToken)
    {
        var placements = ProgrammePlacements(programmeId).AsNoTracking();
        if (level.HasValue)
            placements = placements.Where(placement => placement.Level == level.Value);
        if (studyYear.HasValue)
            placements = placements.Where(placement => placement.StudyYear == studyYear.Value);
        if (semesterPosition.HasValue)
            placements = placements.Where(placement => placement.SemesterPosition == semesterPosition.Value);

        return placements.OrderBy(placement => placement.Level).ThenBy(placement => placement.StudyYear)
            .ThenBy(placement => placement.SemesterPosition)
            .ThenBy(placement => placement.Course.Code).ThenBy(placement => placement.Id)
            .Select(placement => new CurriculumPlacementResponse(
                placement.Id, placement.CourseId, placement.Course.Code, placement.Course.Name,
                placement.Course.CreditUnits, placement.Level, placement.StudyYear, placement.SemesterPosition, placement.Classification))
            .ToListAsync(cancellationToken);
    }

    public async Task<CurriculumPlacementResponse> SavePlacementAsync(
        int programmeId, int? assignmentId, CurriculumPlacementRequest request,
        CancellationToken cancellationToken)
    {
        var rows = await SavePlacementsAsync(programmeId, assignmentId,
            new CurriculumSlot(request.Level, request.StudyYear, request.SemesterPosition), [request], cancellationToken);
        return rows[0];
    }

    public async Task<IReadOnlyList<CurriculumPlacementResponse>> SavePlacementsAsync(
        int programmeId, int? assignmentId, CurriculumSlot slot,
        IReadOnlyList<CurriculumPlacementCourseRequest> requests, CancellationToken cancellationToken)
    {
        var courseIds = requests.Select(request => request.CourseId).ToArray();
        try
        {
            return await CurriculumWriteLock.ExecuteAsync(context, async () =>
            {
                var programme = await FindProgrammeAsync(programmeId, cancellationToken)
                    ?? throw new ResourceNotFoundException($"Programme with ID {programmeId} was not found.");
                var existing = assignmentId.HasValue
                    ? await FindPlacementAsync(programmeId, assignmentId.Value, cancellationToken)
                    : null;

                var slots = await GetValidSlotsAsync(programme, cancellationToken);
                if (!slots.Contains(slot))
                    throw new InvalidResourceException(slots.Length == 0
                        ? "This programme has no configured curriculum slots."
                        : "The requested level or study year and semester position do not form a valid curriculum slot.");

                var courses = await context.Courses.AsNoTracking().Where(course => courseIds.Contains(course.Id))
                    .ToDictionaryAsync(course => course.Id, cancellationToken);
                var missing = courseIds.Except(courses.Keys).Order().ToArray();
                if (missing.Length > 0)
                    throw new ResourceNotFoundException($"Course IDs not found: {string.Join(", ", missing)}.");
                var otherDepartment = courses.Values.Where(course => programme.DepartmentId != course.DepartmentId)
                    .Select(course => course.Id).Order().ToArray();
                if (otherDepartment.Length > 0)
                    throw new InvalidResourceException(
                        $"These course IDs must belong to the programme's department: {string.Join(", ", otherDepartment)}.");

                var conflicts = await FindConflictsAsync(programmeId, assignmentId, courseIds, cancellationToken);
                if (conflicts.Length > 0)
                    throw new DuplicateCurriculumPlacementException(conflicts);

                var placements = new List<CurriculumCourse>(requests.Count);
                if (existing is not null)
                {
                    SetPlacement(existing, slot, requests[0]);
                    placements.Add(existing);
                }
                else
                {
                    var curriculum = await context.Curricula.SingleOrDefaultAsync(
                        curriculum => curriculum.ProgrammeId == programmeId, cancellationToken)
                        ?? new Curriculum { ProgrammeId = programmeId };
                    foreach (var request in requests)
                    {
                        var placement = new CurriculumCourse { Curriculum = curriculum };
                        SetPlacement(placement, slot, request);
                        placements.Add(placement);
                    }
                    context.CurriculumCourses.AddRange(placements);
                }
                await context.SaveChangesAsync(cancellationToken);

                return placements.Select(placement =>
                {
                    var course = courses[placement.CourseId];
                    return new CurriculumPlacementResponse(placement.Id, course.Id, course.Code, course.Name,
                        course.CreditUnits, placement.Level, placement.StudyYear, placement.SemesterPosition, placement.Classification);
                }).ToArray();
            }, cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The write transaction has rolled back. Read the committed placements to identify the conflicting rows.
            var conflicts = await FindConflictsAsync(programmeId, assignmentId, courseIds, cancellationToken);
            throw new DuplicateCurriculumPlacementException(conflicts.Length > 0 ? conflicts : courseIds.Order().ToArray());
        }
    }

    private static void SetPlacement(CurriculumCourse placement, CurriculumSlot slot, CurriculumPlacementCourseRequest request)
    {
        placement.CourseId = request.CourseId;
        placement.Level = slot.Level;
        placement.StudyYear = slot.StudyYear;
        placement.SemesterPosition = slot.SemesterPosition;
        placement.Classification = request.Classification;
    }

    private Task<int[]> FindConflictsAsync(int programmeId, int? assignmentId, int[] courseIds, CancellationToken cancellationToken) =>
        ProgrammePlacements(programmeId).Where(placement =>
                courseIds.Contains(placement.CourseId) && (!assignmentId.HasValue || placement.Id != assignmentId.Value))
            .Select(placement => placement.CourseId).Order().ToArrayAsync(cancellationToken);

    public Task ReplaceStudyPlanAsync(
        int programmeId, HashSet<(int StudyYear, int SemesterPosition)> requested, CancellationToken cancellationToken) =>
        CurriculumWriteLock.ExecuteAsync(context, async () =>
        {
            var programme = await FindProgrammeAsync(programmeId, cancellationToken)
                ?? throw new ResourceNotFoundException($"Programme with ID {programmeId} was not found.");
            if (CurriculumSlotRules.IsUndergraduate(programme))
                throw new InvalidResourceException("Undergraduate curriculum slots are derived from programme duration.");

            var used = await ProgrammePlacements(programmeId)
                .Select(placement => new { placement.StudyYear, placement.SemesterPosition })
                .ToListAsync(cancellationToken);
            if (used.Any(slot => !slot.StudyYear.HasValue || !requested.Contains((slot.StudyYear.Value, slot.SemesterPosition))))
                throw new ResourceHasActiveRecords("The plan would remove a slot used by an existing placement.");

            var curriculum = await context.Curricula.Include(item => item.StudySlots)
                .SingleOrDefaultAsync(item => item.ProgrammeId == programmeId, cancellationToken);
            if (curriculum is null)
            {
                if (requested.Count == 0)
                    return 0;
                curriculum = new Curriculum { ProgrammeId = programmeId };
                context.Curricula.Add(curriculum);
            }

            foreach (var slot in curriculum.StudySlots.ToArray())
            {
                if (!requested.Contains((slot.StudyYear, slot.SemesterPosition)))
                    context.CurriculumStudySlots.Remove(slot);
            }

            var existing = curriculum.StudySlots.Select(slot => (slot.StudyYear, slot.SemesterPosition)).ToHashSet();
            foreach (var slot in requested.Except(existing))
                curriculum.StudySlots.Add(new CurriculumStudySlot
                    { StudyYear = slot.StudyYear, SemesterPosition = slot.SemesterPosition });

            return await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

    public Task DeletePlacementAsync(int programmeId, int assignmentId, CancellationToken cancellationToken) =>
        CurriculumWriteLock.ExecuteAsync(context, async () =>
        {
            var placement = await FindPlacementAsync(programmeId, assignmentId, cancellationToken);
            context.CurriculumCourses.Remove(placement);
            return await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

    private IQueryable<CurriculumCourse> ProgrammePlacements(int programmeId) =>
        context.CurriculumCourses.Where(placement => placement.Curriculum.ProgrammeId == programmeId);

    private async Task<CurriculumCourse> FindPlacementAsync(int programmeId, int assignmentId, CancellationToken cancellationToken) =>
        await ProgrammePlacements(programmeId).SingleOrDefaultAsync(placement => placement.Id == assignmentId, cancellationToken)
        ?? throw new ResourceNotFoundException($"Assignment with ID {assignmentId} was not found in programme {programmeId}.");

}
