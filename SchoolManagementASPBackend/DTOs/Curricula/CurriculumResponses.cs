namespace SchoolManagementASPBackend.DTOs.Curricula;

public sealed record CurriculumPlacementResponse(
    int AssignmentId, int CourseId, string Code, string Name, int CreditUnits,
    int? Level, int? StudyYear, int SemesterPosition, string Classification, int DepartmentId, string DepartmentName);

public sealed record CourseCurriculumPlacementResponse(
    int ProgrammeId, string ProgrammeName, string ProgrammeCode, int AssignmentId,
    int? Level, int? StudyYear, int SemesterPosition, string Classification);

public sealed record CurriculumSlot(int? Level, int? StudyYear, int SemesterPosition);

public sealed record CurriculumTotals(int CourseCount, int CreditUnits);

public sealed record CurriculumResponse(
    bool IsConfigured, IReadOnlyList<int> AvailableLevels, IReadOnlyList<int> AvailableStudyYears,
    IReadOnlyList<int> AvailableSemesterPositions, IReadOnlyList<CurriculumSlot> ValidSlots,
    IReadOnlyList<CurriculumPlacementResponse> Courses, CurriculumTotals Totals);

public sealed record CourseCurriculumPlacementsResponse(
    int CourseId, IReadOnlyList<CourseCurriculumPlacementResponse> Placements);
